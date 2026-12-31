//! Headless test client: logs in to an account server, joins the nexus with the first living
//! character and keeps the connection alive, answering the server as the real client does.
//! Use it against the isolated test servers only.
//!
//!     bsk-bot --account http://127.0.0.1:8082 --credentials <file> [--seconds 60] [--char <id>]
//!             [--gateway ws://127.0.0.1:8095/ws] [--say "/godlands;;/god"] [--wander <tiles>]
//!
//! The credentials file has `email: ...` and `password: ...` lines (test-account.local.txt).
//! With `--gateway`, the game connection goes through the gateway's WebSocket bridge, as the
//! browser client's does. It follows the server's Reconnects (a world change, or a rolling
//! deploy moving it to the new world server) as the client does, each through a new connection.
//! The exit code is 0 if it stayed connected for the whole time.
//!
//! `--say` sends chat lines or commands (split by `;;`), one 3 s after each world is joined or
//! 3 s after the last. `--wander` walks the bot round a circle of that radius about where it
//! joined each world, so several bots keep parts of a realm awake for load tests. `!browse` asks for the
//! Marketplace's listings and `!buy <id>` buys one, as its window does (both logged).
//! `!forge <item type> [slots]` forges that item with those inventory slots (`!forge 0xc3b 4,5`; none:
//! everything from the account's storages), and `!shop <item type>` buys it from a shop's stall in view.
//!
//! `--fight` plays as a player does (`fight.rs`): it circles the nearest enemy, shoots it and
//! uses its ability, with the client's game logic and the game's XML (the client's assets,
//! packaged beside the bot or the repository's). `--class <type>` is the class a new character
//! gets (hex as in the XML, `0x0300`, or a name: rogue, archer, wizard, king, vaelith...), and
//! `--char new` makes one even when the account has living characters (`--skin <0x type>` in a skin
//! the account owns). `--view <tiles>` is the
//! sight radius it asks for, as a large window does (default 15).
//!
//! `--enter <portals>` takes portals by object id (split by `;;`, the first that matches in each
//! world, each once): `"Wine Cellar Portal;;Oryx's Sanctuary Portal"` follows Oryx 1 and 2 down
//! the chain as their portals appear. It reads the game's XML as `--fight` does.
//!
//! `--arena-vote <actions>` votes in the Arena (split by `;`): at each break, the actions in
//! turn as `ArenaVote`s (0 for the next wave, 1 to 5 to combine that many waves), and it logs
//! every `ArenaVotes` (`"5;0"`: pick +5, then vote Next).
//!
//! `--visit-answer <yes|no|wait>` says in each world that it can show visit requests (as the
//! client does), logs each `VisitRequest` and answers it Yes or No at once, or never (`wait`, to
//! let it time out).
//!
//! `--ping <kinds>` says in each world that it can show pings (as the client does), logs each
//! `PingShow`, and once the server has answered sends the kinds (split by `;`: 0 look, 1 danger,
//! 2 go, 3 loot, 4 help) a second apart, two tiles east of where it stands; `--ping ""` only
//! listens.
//!
//! `--vault <moves>` moves items to and from the first Vault Chest it has seen, the top one then
//! the left (the guild vault's first in a guild hall), split by `;`: `put <inventory slot> <chest slot>` or
//! `take <chest slot> <inventory slot>` (`hardput`, `hardtake` the first Hard Mode chest's, `rewardtake`
//! the Hard Mode court's reward chest's). It walks up to the chest, swaps the two slots, logs the
//! server's InvResult (0 done, 1 refused) and goes on to the next a second later. `usechest <chest slot>`
//! uses the item where it lies in the chest. `upgrade` buys
//! the Guild Hall Upgrade in the hall instead (and logs the BuyResult), `buychest` buys the
//! nearest closed chest in the vault with fame (`buychest gold` with gold; the BuyResult and
//! each closed chest's prices are logged), `goto <x> <y>` walks to a tile (to bring something out
//! of sight into view) and `wait <seconds>` waits.

mod fight;


use bsk_net::{account, http, login, GameSocket, SocketEvent, Target};
use bsk_proto::{ClientMessage, PlayerText, ServerMessage, WorldPos};
use bsk_session::{Event, HelloParams, Join, Phase, Session, NEXUS_GAME_ID};
use std::collections::BTreeMap;
use std::time::{Duration, Instant};

struct Args {
    account: String,
    credentials: String,
    seconds: u64,
    char_id: Option<i32>,
    gateway: Option<String>,
    say: Vec<String>,
    wander: f32,
    fight: bool,
    class: u16,
    view: i32,
    enter: Vec<String>,
    arena_vote: Vec<u8>,
    vault: Vec<VaultMove>,
    /// `--visit-answer`: 1 yes, 0 no, None to leave requests unanswered; unset, no subscribing.
    visit_answer: Option<Option<u8>>,
    /// `--ping`: the kinds to ping in each world; unset, no pings.
    ping: Option<Vec<u8>>,
    /// `--shots`: log every enemy volley (who fired, projectile id, shots and spread).
    shots: bool,
    /// `--death-fame`: ask what the character's death would pay now (the Records' Death fame)
    /// every 3 s in game, and log each answer.
    death_fame: bool,
    /// `--linger`: stay at the grave as a ghost when the character dies (Grave 255 in each world).
    linger: bool,
    /// `--hard`: the new character (no `--char`) is a Hard Mode one.
    hard: bool,
    /// `--skin <0x type>`: the skin the new character wears (one the account owns).
    skin: u16,
}

/// One of `--vault`'s moves.
#[derive(Clone, Copy)]
enum VaultMove {
    /// inventory slot, chest slot
    Put(u8, u8),
    /// chest slot, inventory slot
    Take(u8, u8),
    /// the same with the vault's first Hard Mode chest
    HardPut(u8, u8),
    HardTake(u8, u8),
    /// Out of (into, refused) the Hard Mode court's reward chest.
    RewardTake(u8, u8),
    RewardPut(u8, u8),
    /// one of our own slots to another (254 and 255 are the potion stacks)
    Swap(u8, u8),
    /// use the item in one of our own slots
    Use(u8),
    /// use the item in one of the chest's slots where it lies
    UseChest(u8),
    /// move an empty chest (its number, from 0) to the Hard Mode section (1) or back (0)
    MoveChest(u8, u8),
    Upgrade,
    /// a closed vault chest, with gold (0) or fame (1)
    BuyChest(u8),
    Goto(f32, f32),
    Wait(u64),
}

/// The classes' object types, for `--class`.
const CLASSES: &[(&str, u16)] = &[
    ("rogue", 0x0300), ("archer", 0x0307), ("wizard", 0x030e), ("priest", 0x0310), ("warrior", 0x031d),
    ("knight", 0x031e), ("paladin", 0x031f), ("assassin", 0x0320), ("necromancer", 0x0321), ("huntress", 0x0322),
    ("mystic", 0x0323), ("trickster", 0x0324), ("sorcerer", 0x0325), ("ninja", 0x0326),
    ("bard", 0x031c), ("vaelith", 0x5719),
];

/// A shop stall's item (`StatDataType.MerchandiseType`).
const MERCHANDISE_TYPE: u8 = 34;

/// An item type, in hex (`0xc6c`) or not.
fn item_type(v: &str) -> Option<u16> {
    v.strip_prefix("0x").map_or_else(|| v.parse().ok(), |h| u16::from_str_radix(h, 16).ok())
}

fn parse_class(v: &str) -> Result<u16, String> {
    if let Some(hex) = v.strip_prefix("0x") {
        return u16::from_str_radix(hex, 16).map_err(|e| format!("--class: {e}"));
    }
    CLASSES.iter().find(|c| c.0.eq_ignore_ascii_case(v)).map(|c| c.1).ok_or(format!("--class: no class {v}"))
}

fn parse_args() -> Result<Args, String> {
    let mut args =
        Args { account: String::new(), credentials: String::new(), seconds: 60, char_id: None, gateway: None, say: Vec::new(), wander: 0.0, fight: false, class: 0x030e, view: 15, enter: Vec::new(), arena_vote: Vec::new(), vault: Vec::new(), visit_answer: None, ping: None, shots: false, death_fame: false, linger: false, hard: false, skin: 0 };
    let mut it = std::env::args().skip(1);
    while let Some(a) = it.next() {
        let mut value = || it.next().ok_or(format!("{a} needs a value"));
        match a.as_str() {
            "--account" => args.account = value()?,
            "--credentials" => args.credentials = value()?,
            "--seconds" => args.seconds = value()?.parse().map_err(|e| format!("--seconds: {e}"))?,
            // `new`: a new character of `--class`, whatever the account has (0 is never an id)
            "--char" => {
                let v = value()?;
                args.char_id = Some(if v == "new" { 0 } else { v.parse().map_err(|e| format!("--char: {e}"))? });
            }
            "--gateway" => args.gateway = Some(value()?),
            "--say" => args.say = value()?.split(";;").map(|l| l.trim().to_owned()).filter(|l| !l.is_empty()).collect(),
            "--wander" => args.wander = value()?.parse().map_err(|e| format!("--wander: {e}"))?,
            "--fight" => args.fight = true,
            "--hard" => args.hard = true,
            "--shots" => args.shots = true,
            "--death-fame" => args.death_fame = true,
            "--linger" => args.linger = true,
            "--class" => args.class = parse_class(&value()?)?,
            "--skin" => {
                let v = value()?;
                args.skin = u16::from_str_radix(v.trim_start_matches("0x").trim_start_matches("0X"), 16).map_err(|e| format!("--skin: {e}"))?;
            }
            "--view" => args.view = value()?.parse().map_err(|e| format!("--view: {e}"))?,
            "--arena-vote" => {
                args.arena_vote = value()?.split(';').filter(|v| !v.trim().is_empty()).map(|v| v.trim().parse().map_err(|e| format!("--arena-vote: {e}"))).collect::<Result<_, _>>()?
            }
            "--vault" => {
                for m in value()?.split(';').map(str::trim).filter(|m| !m.is_empty()) {
                    let p: Vec<&str> = m.split_whitespace().collect();
                    let n = |i: usize| p.get(i).and_then(|v| v.parse::<u8>().ok()).ok_or_else(|| format!("--vault: {m}"));
                    args.vault.push(match p[0] {
                        "put" => VaultMove::Put(n(1)?, n(2)?),
                        "take" => VaultMove::Take(n(1)?, n(2)?),
                        "hardput" => VaultMove::HardPut(n(1)?, n(2)?),
                        "hardtake" => VaultMove::HardTake(n(1)?, n(2)?),
                        "rewardtake" => VaultMove::RewardTake(n(1)?, n(2)?),
                        "rewardput" => VaultMove::RewardPut(n(1)?, n(2)?),
                        "swap" => VaultMove::Swap(n(1)?, n(2)?),
                        "use" => VaultMove::Use(n(1)?),
                        "usechest" => VaultMove::UseChest(n(1)?),
                        "movechest" => VaultMove::MoveChest(n(1)?, n(2)?),
                        "upgrade" => VaultMove::Upgrade,
                        "buychest" => VaultMove::BuyChest(if p.get(1) == Some(&"gold") { 0 } else { 1 }),
                        "goto" => VaultMove::Goto(n(1)? as f32 + 0.5, n(2)? as f32 + 0.5),
                        "wait" => VaultMove::Wait(n(1)? as u64),
                        _ => return Err(format!("--vault: {m}")),
                    });
                }
            }
            "--visit-answer" => {
                args.visit_answer = Some(match value()?.as_str() {
                    "yes" => Some(1),
                    "no" => Some(0),
                    "wait" => None,
                    v => return Err(format!("--visit-answer: {v} (yes, no or wait)")),
                })
            }
            "--ping" => {
                args.ping = Some(value()?.split(';').filter(|v| !v.trim().is_empty()).map(|v| v.trim().parse().map_err(|e| format!("--ping: {e}"))).collect::<Result<_, _>>()?)
            }
            "--enter" => args.enter = value()?.split(";;").map(|l| l.trim().to_owned()).filter(|l| !l.is_empty()).collect(),
            _ => return Err(format!("unknown argument {a}")),
        }
    }
    if args.account.is_empty() || args.credentials.is_empty() {
        return Err("usage: bsk-bot --account <url> --credentials <file> [--seconds N] [--char ID]".into());
    }
    Ok(args)
}

fn read_credentials(path: &str) -> Result<(String, String), String> {
    let text = std::fs::read_to_string(path).map_err(|e| format!("{path}: {e}"))?;
    let field = |name: &str| {
        text.lines()
            .find_map(|l| l.strip_prefix(name).and_then(|r| r.strip_prefix(':')).map(|v| v.trim().to_owned()))
            .ok_or(format!("{path}: no '{name}:' line"))
    };
    Ok((field("email")?, field("password")?))
}

fn wait<T>(pending: bsk_net::Pending<T>) -> T {
    loop {
        if let Some(v) = pending.take() {
            return v;
        }
        std::thread::sleep(Duration::from_millis(5));
    }
}

fn run(args: Args) -> Result<(), String> {
    let (email, password) = read_credentials(&args.credentials)?;
    let base = args.account.trim_end_matches('/');

    let xml = wait(http::post_form(&format!("{base}/char/list"), &[("guid", &email), ("password", &password)]))?;
    let list = account::parse_char_list(&xml)?;
    // with no living character (a fresh test account), a new Wizard
    let ch = match args.char_id {
        Some(0) => None,
        Some(id) => Some(list.chars.iter().find(|c| c.id == id).ok_or(format!("no character {id}"))?),
        None => list.chars.iter().find(|c| !c.dead),
    };
    let server = list.servers.first().ok_or("the account server lists no world servers")?;
    match ch {
        Some(ch) => log::info!(
            "character {} (type 0x{:04x}, level {}), server {} at {}:{}",
            ch.id, ch.object_type, ch.level, server.name, server.host, server.port
        ),
        None => log::info!("a new character (type 0x{:04x}), server {} at {}:{}", args.class, server.name, server.host, server.port),
    }
    let mut char_id = ch.map(|c| c.id);
    let join = |char_id: Option<i32>| match char_id {
        Some(char_id) => Join::Load { char_id },
        None => Join::Create { class_type: args.class, skin_type: args.skin, hard: args.hard },
    };

    // Through the gateway the same way the desktop client goes (wss with BSK_CA, as in its tests).
    let mut target = Target { host: server.host.clone(), port: server.port, gateway: args.gateway.clone() };
    let mut socket = GameSocket::connect(&target);
    let started = Instant::now();
    let now = || started.elapsed().as_millis() as i32;
    // sealed with the servers' key from the character list (the legacy key from an older server)
    log::info!("Hello sealed with {}", if list.hello_key.is_empty() { "the legacy key" } else { "the servers' key" });
    let (guid, password) = (login::seal(&list.hello_key, &email), login::seal(&list.hello_key, &password));
    let hello = |game_id: i32, key_time: i32, key: Vec<u8>| HelloParams {
        build_version: login::BUILD_VERSION.into(),
        game_id,
        guid: guid.clone(),
        password: password.clone(),
        key_time,
        key,
    };
    let (mut session, first) = Session::start(hello(NEXUS_GAME_ID, -1, vec![]), join(char_id));
    socket.send(&first);

    let mut received: BTreeMap<&'static str, u32> = BTreeMap::new();
    let mut sent: BTreeMap<&'static str, u32> = BTreeMap::new();
    let mut objects = std::collections::HashSet::new();
    // object id to object type, for --shots
    let mut types = std::collections::HashMap::new();
    let mut out: Vec<ClientMessage> = Vec::new();
    let deadline = started + Duration::from_secs(args.seconds);
    let mut next_report = started + Duration::from_secs(10);
    // The round trips the server measured (each Ping carries its recent average), this report.
    let mut rtts: Vec<i32> = Vec::new();
    // Gaps between NewTicks as they arrive here (100 ms when nothing holds them up), this report.
    let mut last_tick: Option<Instant> = None;
    let mut tick_gaps: Vec<u128> = Vec::new();
    let mut reconnects = 0;
    // --say: the lines still to send and when the next may go; --wander: since when it walks
    let mut say = args.say.iter();
    // `!shop`: what each shop stall seen sells, by its object id
    let mut stalls: std::collections::HashMap<i32, i32> = Default::default();
    let mut next_say: Option<Instant> = None;
    let mut circle: Option<Instant> = None;
    let mut last_step = Instant::now();
    // --fight: the game's data and the fighting, a frame every 16 ms as the client's
    let data = if args.fight || args.shots || !args.enter.is_empty() { Some(load_data()?) } else { None };
    // --enter: the portals not yet taken
    let mut enter = args.enter.clone();
    let mut fighter = fight::Fighter::new();
    let mut last_frame = Instant::now();
    // --arena-vote: asked for the Arena's votes in this world; voting was open at the last ArenaVotes
    let mut arena_asked = false;
    let mut arena_open = false;
    // --vault: the moves left, the chest seen in this world, and when the next move may go
    let mut vault = args.vault.iter();
    let mut vault_move = vault.next();
    let mut chest: Option<(i32, WorldPos)> = None;
    let mut upgrade: Option<(i32, WorldPos)> = None;
    // the vault's closed chests (0x0505), to buy the nearest
    let mut closed: Vec<(i32, WorldPos)> = Vec::new();
    let mut vault_at: Option<Instant> = None;
    let mut hard_chest: Option<(i32, WorldPos)> = None;
    let mut reward_chest: Option<(i32, WorldPos)> = None;
    // the quests' ids, in the quest log's order (`!quest <n>`)
    let mut quests: Vec<String> = Vec::new();
    // --ping: the kinds still to send in this world, and when the next may go (once the server answered)
    let mut pings: Vec<u8> = Vec::new();
    let mut next_ping: Option<Instant> = None;
    let mut next_death_fame: Option<Instant> = None;

    let result = loop {
        if Instant::now() >= deadline {
            break Ok(());
        }
        if next_say.is_some_and(|t| Instant::now() >= t) {
            next_say = None;
            if let Some(line) = say.next() {
                log::info!("saying {line}");
                // the Marketplace's messages, as its window sends them: `!browse`, `!buy <id>`,
                // `!takeback <id>` (our listing), `!collect` (all that fits out of our box),
                // `!sellvault <chest> <slot> <price>` (for fame, a day). The quest log's and the
                // Warcaller's: `!quests`, then `!quest <its place, from 0>`, `!bonus daily`, and
                // `!goal <tier> [run]` (254 all). `!vault`: the vault window's contents.
                if line == "!browse" {
                    socket.send(&bsk_proto::MarketBrowse { version: -1, gold: Some(1), tax_totals: Some(1), deals: Some(1) }.into());
                } else if let Some(id) = line.strip_prefix("!buy ").and_then(|v| v.trim().parse().ok()) {
                    socket.send(&bsk_proto::MarketAct { action: 1, id, price: 0 }.into());
                } else if let Some(id) = line.strip_prefix("!takeback ").and_then(|v| v.trim().parse().ok()) {
                    socket.send(&bsk_proto::MarketAct { action: 2, id, price: 0 }.into());
                } else if let Some(v) = line.strip_prefix("!sellvault ") {
                    let n: Vec<i32> = v.split_whitespace().filter_map(|n| n.parse().ok()).collect();
                    match n[..] {
                        [chest, slot, price] => socket.send(
                            &bsk_proto::MarketSell {
                                from_vault: true, chest, slot: slot as u8, price, hours: 24, currency: None, auction: None, buyout: None, offers: None,
                            }
                            .into(),
                        ),
                        _ => log::warn!("!sellvault <chest> <slot> <price>, not {v}"),
                    }
                } else if line == "!quests" {
                    socket.send(&bsk_proto::QuestsRequest {}.into());
                } else if let Some(id) = line.strip_prefix("!quest ").and_then(|v| v.trim().parse::<usize>().ok()).and_then(|n| quests.get(n)) {
                    socket.send(&bsk_proto::QuestClaim { kind: 0, id: id.clone() }.into());
                } else if let Some(period) = line.strip_prefix("!bonus ") {
                    socket.send(&bsk_proto::QuestClaim { kind: 1, id: period.trim().into() }.into());
                } else if let Some(v) = line.strip_prefix("!goal ") {
                    let mut p = v.split_whitespace();
                    let tier = p.next().and_then(|t| t.parse().ok()).unwrap_or(254);
                    socket.send(&bsk_proto::CommunityClaim { key: p.next().unwrap_or("").into(), tier }.into());
                } else if line == "!vault" {
                    socket.send(&bsk_proto::VaultContentsRequest {}.into());
                } else if line == "!collect" {
                    socket.send(&bsk_proto::MarketAct { action: 3, id: 0, price: 0 }.into());
                } else if let Some(v) = line.strip_prefix("!forge ") {
                    let mut p = v.split_whitespace();
                    let slots = p.clone().nth(1).unwrap_or("").split(',').filter_map(|s| s.parse().ok()).collect::<Vec<u8>>();
                    match p.next().and_then(item_type) {
                        Some(result) => socket.send(&bsk_proto::Forge { result, slots: bsk_proto::List8(slots) }.into()),
                        None => log::warn!("!forge: no item type in {v}"),
                    }
                } else if let Some(v) = line.strip_prefix("!shop ") {
                    match item_type(v.trim()).and_then(|t| stalls.iter().find(|s| *s.1 == t as i32)) {
                        Some((&object_id, _)) => socket.send(&bsk_proto::Buy { object_id, currency: None }.into()),
                        None => log::warn!("!shop: no stall in view sells {v}, only {:x?}", stalls.values()),
                    }
                } else {
                    socket.send(&PlayerText { text: line.clone() }.into());
                }
                next_say = Some(Instant::now() + Duration::from_secs(3));
            }
        }
        if args.death_fame && session.position.is_some() && next_death_fame.is_none_or(|t| Instant::now() >= t) {
            next_death_fame = Some(Instant::now() + Duration::from_secs(3));
            socket.send(&bsk_proto::DeathFameAsk {}.into());
        }
        if next_ping.is_some_and(|t| Instant::now() >= t) {
            next_ping = None;
            if let (false, Some(pos)) = (pings.is_empty(), session.position) {
                let kind = pings.remove(0);
                log::info!("pinging {kind} at ({:.1}, {:.1})", pos.x + 2.0, pos.y);
                socket.send(&bsk_proto::PingMark { kind, x: pos.x + 2.0, y: pos.y, z: 0.0, target_id: 0 }.into());
                next_ping = Some(Instant::now() + Duration::from_secs(1));
            }
        }
        if let (true, Some(data)) = (args.fight, &data) {
            if last_frame.elapsed() >= Duration::from_millis(16) {
                let dt = last_frame.elapsed().as_millis() as i32;
                last_frame = Instant::now();
                let t = now();
                let mut msgs = Vec::new();
                if let Some(pos) = fighter.frame(t, dt, session.last_move_time().unwrap_or(t), data, &mut msgs) {
                    session.set_position(pos, t);
                }
                for m in msgs {
                    *sent.entry(m.name()).or_default() += 1;
                    socket.send(&m);
                }
            }
        }
        // where the move is done: by the chest, the upgrade, or a tile (0 for no object)
        let goal = match vault_move {
            Some(VaultMove::Upgrade) => upgrade.map(|(id, at)| (id, WorldPos { x: at.x, y: at.y + 0.8 })),
            Some(VaultMove::BuyChest(_)) => session.position.and_then(|p| {
                let d = |a: WorldPos| (a.x - p.x).powi(2) + (a.y - p.y).powi(2);
                closed.iter().min_by(|a, b| d(a.1).total_cmp(&d(b.1))).map(|&(id, at)| (id, WorldPos { x: at.x, y: at.y + 0.8 }))
            }),
            Some(VaultMove::HardPut(..) | VaultMove::HardTake(..)) => hard_chest.map(|(id, at)| (id, WorldPos { x: at.x, y: at.y + 0.8 })),
            Some(VaultMove::RewardTake(..) | VaultMove::RewardPut(..)) => reward_chest.map(|(id, at)| (id, WorldPos { x: at.x, y: at.y + 0.8 })),
            Some(VaultMove::MoveChest(..) | VaultMove::Swap(..) | VaultMove::Use(_)) => session.position.map(|p| (0, p)),
            Some(&VaultMove::Goto(x, y)) => Some((0, WorldPos { x, y })),
            Some(VaultMove::Wait(_)) => Some((0, WorldPos { x: -1.0, y: -1.0 })),
            _ => chest.map(|(id, at)| (id, WorldPos { x: at.x, y: at.y + 0.8 })),
        };
        let due = vault_at.is_some_and(|t| Instant::now() >= t);
        if let (true, Some(&mv), Some((target, at)), Some(p), Some(me)) = (due, vault_move, goal, session.position, session.object_id) {
            if let VaultMove::Wait(secs) = mv {
                log::info!("vault: waiting {secs} s");
                vault_move = vault.next();
                vault_at = Some(Instant::now() + Duration::from_secs(secs));
            } else if last_step.elapsed() >= Duration::from_millis(100) {
                last_step = Instant::now();
                let (dx, dy) = (at.x - p.x, at.y - p.y);
                let d = (dx * dx + dy * dy).sqrt();
                if d > 0.3 {
                    let k = (0.4 / d).min(1.0);
                    session.set_position(WorldPos { x: p.x + dx * k, y: p.y + dy * k }, now());
                } else {
                    match mv {
                        VaultMove::Upgrade => {
                            log::info!("vault: buying the hall upgrade (object {target})");
                            socket.send(&bsk_proto::Buy { object_id: target, currency: None }.into());
                        }
                        VaultMove::BuyChest(currency) => {
                            log::info!("vault: buying the closed chest {target} with {}", if currency == 0 { "gold" } else { "fame" });
                            socket.send(&bsk_proto::Buy { object_id: target, currency: Some(currency) }.into());
                            closed.retain(|&(id, _)| id != target);
                        }
                        VaultMove::MoveChest(chest, hard) => {
                            log::info!("vault: chest {chest} to {}", if hard != 0 { "Hard Mode" } else { "the garden" });
                            socket.send(&bsk_proto::VaultChestMove { chest: chest as u16, hard: hard != 0 }.into());
                        }
                        VaultMove::Swap(a, b) => {
                            log::info!("vault: slot {a} to {b}");
                            let slot = |slot_id| bsk_proto::SlotObject { object_id: me, slot_id, object_type: 0 };
                            socket.send(&bsk_proto::InvSwap { time: now(), position: p, slot_object1: slot(a), slot_object2: slot(b) }.into());
                        }
                        VaultMove::Use(slot_id) => {
                            log::info!("vault: using slot {slot_id}");
                            let slot_object = bsk_proto::SlotObject { object_id: me, slot_id, object_type: 0 };
                            socket.send(&bsk_proto::UseItem { time: now(), slot_object, item_use_pos: p, use_type: 1 }.into());
                        }
                        VaultMove::UseChest(slot_id) => {
                            log::info!("vault: using slot {slot_id} of chest {target}");
                            let slot_object = bsk_proto::SlotObject { object_id: target, slot_id, object_type: 0 };
                            socket.send(&bsk_proto::UseItem { time: now(), slot_object, item_use_pos: p, use_type: 1 }.into());
                        }
                        VaultMove::Put(a, b) | VaultMove::Take(a, b) | VaultMove::HardPut(a, b) | VaultMove::HardTake(a, b) | VaultMove::RewardTake(a, b) | VaultMove::RewardPut(a, b) => {
                            let put = matches!(mv, VaultMove::Put(..) | VaultMove::HardPut(..) | VaultMove::RewardPut(..));
                            let mine = bsk_proto::SlotObject { object_id: me, slot_id: if put { a } else { b }, object_type: 0 };
                            let theirs = bsk_proto::SlotObject { object_id: target, slot_id: if put { b } else { a }, object_type: 0 };
                            let (from, to) = if put { (mine, theirs) } else { (theirs, mine) };
                            log::info!("vault: {} (chest {target})", if put { format!("put inventory {a} into slot {b}") } else { format!("take slot {a} into inventory {b}") });
                            socket.send(&bsk_proto::InvSwap { time: now(), position: p, slot_object1: from, slot_object2: to }.into());
                        }
                        _ => log::info!("vault: at ({}, {})", at.x, at.y),
                    }
                    vault_move = vault.next();
                    vault_at = Some(Instant::now() + Duration::from_secs(1));
                }
            }
        }
        if !args.fight && args.wander > 0.0 && last_step.elapsed() >= Duration::from_millis(100) {
            last_step = Instant::now();
            if let (Some(since), Some(p)) = (circle, session.position) {
                // 3 tiles a second, turning so a lap is a circle of that radius; stepping from
                // where we are follows the server's teleports (Goto)
                let angle = since.elapsed().as_secs_f32() * 3.0 / args.wander;
                let pos = WorldPos { x: p.x - 0.3 * angle.sin(), y: p.y + 0.3 * angle.cos() };
                session.set_position(pos, now());
            }
        }
        let Some(event) = socket.poll() else {
            std::thread::sleep(Duration::from_millis(2));
            if Instant::now() >= next_report {
                next_report += Duration::from_secs(10);
                let ping = match (rtts.iter().min(), rtts.iter().max()) {
                    (Some(lo), Some(hi)) => {
                        format!(", ping {lo}-{hi} ms (avg {})", rtts.iter().sum::<i32>() / rtts.len() as i32)
                    }
                    _ => String::new(),
                };
                rtts.clear();
                tick_gaps.sort_unstable();
                let gaps = match tick_gaps.last() {
                    Some(max) => format!(
                        ", tick gaps p50 {} p90 {} max {max} ms, {} over 150",
                        tick_gaps[tick_gaps.len() / 2],
                        tick_gaps[tick_gaps.len() * 9 / 10],
                        tick_gaps.iter().filter(|&&g| g > 150).count()
                    ),
                    None => String::new(),
                };
                tick_gaps.clear();
                let fights = if args.fight {
                    format!(", {} shots, {} hits, {} abilities", fighter.shots, fighter.hits, fighter.abilities)
                } else {
                    String::new()
                };
                log::info!(
                    "{:>3} s: {} ticks, {} objects seen{ping}{gaps}{fights}",
                    started.elapsed().as_secs(),
                    received.get("NewTick").unwrap_or(&0),
                    objects.len()
                );
            }
            continue;
        };
        match event {
            SocketEvent::Connected => log::info!("connected"),
            SocketEvent::Closed(why) => break Err(format!("disconnected after {} ms: {why}", now())),
            SocketEvent::Message(msg) => {
                *received.entry(msg.name()).or_default() += 1;
                if let (true, Some(data)) = (args.fight, &data) {
                    fighter.handle(&msg, now(), data);
                }
                match &*msg {
                    ServerMessage::Ping(p) if p.round_trip_time >= 0 => rtts.push(p.round_trip_time),
                    ServerMessage::NewTick(_) => {
                        if let Some(last) = last_tick.replace(Instant::now()) {
                            tick_gaps.push(last.elapsed().as_millis());
                        }
                    }
                    ServerMessage::Update(u) => {
                        objects.extend(u.new_objs.iter().map(|o| o.status.object_id));
                        types.extend(u.new_objs.iter().map(|o| (o.status.object_id, o.object_type as u16)));
                        if upgrade.is_none() {
                            if let Some(o) = u.new_objs.iter().find(|o| (0x0736..=0x0738).contains(&o.object_type)) {
                                upgrade = Some((o.status.object_id, o.status.pos));
                            }
                        }
                        for o in u.new_objs.iter().filter(|o| o.object_type == 0x0505) {
                            closed.push((o.status.object_id, o.status.pos));
                            let stat = |id: u8| o.status.stats.iter().find(|s| s.id == id).map(|s| format!("{:?}", s.value));
                            log::info!("closed chest {}: fame price {:?}, gold price {:?}", o.status.object_id, stat(36), stat(221));
                        }
                        for o in u.new_objs.iter() {
                            if let Some(bsk_proto::StatValue::Int(t)) = o.status.stats.iter().find(|s| s.id == MERCHANDISE_TYPE).map(|s| &s.value) {
                                stalls.insert(o.status.object_id, *t);
                            }
                        }
                        // the guild vault's first chest: the top one, then the left (GuildHallWorld's order)
                        if let Some(o) = u.new_objs.iter().find(|o| o.object_type == 0x0513) {
                            log::info!("Hard Mode chest {} at ({}, {})", o.status.object_id, o.status.pos.x, o.status.pos.y);
                            hard_chest.get_or_insert((o.status.object_id, o.status.pos));
                        }
                        if let Some(o) = u.new_objs.iter().find(|o| o.object_type == 0x0745 || o.object_type == 0x0746) {
                            log::info!("reward chest {} ({}) at ({}, {})", o.status.object_id, if o.object_type == 0x0745 { "open" } else { "closed" }, o.status.pos.x, o.status.pos.y);
                            reward_chest = Some((o.status.object_id, o.status.pos));
                        }
                        for o in u.new_objs.iter().filter(|o| o.object_type == 0x0504) {
                            let key = |p: WorldPos| (p.y as i32, p.x as i32);
                            if chest.is_none_or(|(_, at)| key(o.status.pos) < key(at)) {
                                chest = Some((o.status.object_id, o.status.pos));
                            }
                        }
                        for o in u.new_objs.iter() {
                            log::trace!("object {} type 0x{:04x} at ({}, {})", o.status.object_id, o.object_type, o.status.pos.x, o.status.pos.y);
                            let id = data.as_ref().and_then(|d| d.objects.get(&(o.object_type as u16))).map(|d| d.id.as_str());
                            if let Some(i) = id.and_then(|id| enter.iter().position(|e| e == id)) {
                                log::info!("entering {} (object {} at ({}, {}))", enter[i], o.status.object_id, o.status.pos.x, o.status.pos.y);
                                enter.remove(i);
                                socket.send(&bsk_proto::UsePortal { object_id: o.status.object_id }.into());
                                break;
                            }
                        }
                        if let Some(me) = u.new_objs.iter().find(|o| Some(o.status.object_id) == session.object_id) {
                            let stats: Vec<String> =
                                me.status.stats.iter().map(|s| format!("{}={:?}", s.id, s.value)).collect();
                            log::debug!("our stats: {}", stats.join(" "));
                        }
                    }
                    ServerMessage::EnemyShoot(s) if args.shots => {
                        let name = types.get(&s.owner_id).and_then(|t| data.as_ref().and_then(|d| d.objects.get(t))).map_or("?", |d| d.id.as_str());
                        let (n, inc) = s.spread.as_ref().map_or((1, 0.0), |sp| (sp.num_shots, sp.angle_inc));
                        log::info!(
                            "shot {name} ({}): projectile {} x{n}, {:.0} deg apart, from {:.0} deg, damage {}",
                            s.owner_id, s.bullet_type, inc.to_degrees(), s.angle.to_degrees(), s.damage
                        );
                    }
                    ServerMessage::VaultContents(v) => {
                        for (i, c) in v.chests.iter().enumerate() {
                            let hard = v.hard.as_ref().is_some_and(|h| h[i]);
                            log::info!("vault: chest {i} at ({}, {}){}: {:?}", c.x, c.y, if hard { " Hard Mode" } else if c.gift { " gift" } else { "" }, v.items.iter().filter(|g| g.chest as usize == i).map(|g| (g.slot, g.item)).collect::<Vec<_>>());
                        }
                        for s in v.seals.iter().flat_map(|s| s.iter()) {
                            log::info!("vault: sealed {s:?}");
                        }
                    }
                    ServerMessage::InvResult(r) => log::info!("vault: InvResult {}", r.result),
                    ServerMessage::BuyResult(r) => log::info!("vault: BuyResult {} {}", r.result, r.result_string),
                    ServerMessage::ForgeResult(r) => log::info!("forge: {} 0x{:x} for {} fame {}", r.success, r.item, r.fame, r.message),
                    ServerMessage::MarketResult(r) => log::info!("market: {} {} (fame {}, gold {:?})", r.ok, r.message, r.fame, r.gold),
                    ServerMessage::MarketListings(m) => {
                        let currencies = m.listing_currencies.as_ref().map(|c| c.0.clone()).unwrap_or_default();
                        for (i, l) in m.listings.iter().enumerate() {
                            let unit = if currencies.get(i) == Some(&0) { "gold" } else { "fame" };
                            log::info!("market: listing {} item 0x{:04x} for {} {unit} by {}", l.id, l.item_type, l.price, l.seller);
                        }
                        log::info!("market: tax {}%, gold tax {:?}", m.tax, m.gold_tax);
                    }
                    ServerMessage::Text(t) if !t.text.is_empty() => {
                        log::info!("chat <{}> {}", t.name, t.text)
                    }
                    ServerMessage::QuestsData(d) => {
                        quests = d.quests.iter().map(|q| q.id.clone()).collect();
                        for (i, q) in d.quests.iter().enumerate() {
                            log::info!("quest {i}: {} {}/{}{}", q.id, q.progress, q.goal, if q.claimed { " claimed" } else { "" });
                        }
                    }
                    ServerMessage::QuestResult(r) => log::info!("quest claim {}: {}", if r.success { "done" } else { "refused" }, r.message),
                    ServerMessage::QuestNotice(n) => log::info!("quest notice: {} {}", n.title, n.text),
                    ServerMessage::CommunityNotice(n) => log::info!("community notice {}: {} {}", n.kind, n.title, n.text),
                    // what shows over a player or monster: heals ("+40"), "Lucky!" and the rest
                    ServerMessage::Notification(n) => log::info!("notification over {}: {}", n.object_id, n.text),
                    ServerMessage::GraveInfo(g) => log::info!("lingering at the grave for {} ms", g.ms),
                    ServerMessage::DeathFame(d) => {
                        let met: Vec<String> = d.lines.iter().filter(|l| l.met).map(|l| format!("{} +{}", l.name, l.amount)).collect();
                        log::info!("death fame: base {} total {} ({})", d.base_fame, d.total, met.join(", "));
                    }
                    ServerMessage::VisitRequest(v) => {
                        let what = if v.summon == Some(true) { "summon" } else { "visit" };
                        log::info!("{what} request {} from {} into {} ({} s)", v.id, v.name, v.world, v.seconds);
                        if let (true, Some(Some(answer))) = (v.seconds > 0, args.visit_answer) {
                            log::info!("visit answer {answer}");
                            socket.send(&bsk_proto::VisitAnswer { id: v.id, answer }.into());
                        }
                    }
                    ServerMessage::PingShow(p) => {
                        log::info!("ping {} from {} (object {}, relation {}) at ({:.1}, {:.1}, {:.1}) on {}", p.kind, p.name, p.player_id, p.relation, p.x, p.y, p.z, p.target_id);
                        if p.kind == 255 {
                            pings = args.ping.clone().unwrap_or_default();
                            next_ping = Some(Instant::now() + Duration::from_secs(1));
                        }
                    }
                    ServerMessage::ImminentArenaWave(w) => {
                        log::info!("arena wave {} state {}", w.wave, w.current_state);
                        if !args.arena_vote.is_empty() && !std::mem::replace(&mut arena_asked, true) {
                            socket.send(&bsk_proto::ArenaVote { action: 255 }.into());
                        }
                    }
                    ServerMessage::ArenaVotes(v) => {
                        let voters: Vec<String> = v.voters.iter().map(|p| format!("{}{}{}", p.name, if p.next { " next" } else { "" }, if p.pick > 0 { format!(" +{}", p.pick) } else { String::new() })).collect();
                        log::info!(
                            "arena votes: open {} wave {} next {}/{} combine {} (max {}, needs {}) starting {} [{}]",
                            v.open, v.next_wave, v.voters.iter().filter(|p| p.next).count(), v.next_needed, v.combine, v.max_combine, v.combine_needed, v.starting, voters.join(", ")
                        );
                        if v.open && !arena_open {
                            for &action in &args.arena_vote {
                                log::info!("arena vote {action}");
                                socket.send(&bsk_proto::ArenaVote { action }.into());
                            }
                        }
                        arena_open = v.open;
                    }
                    _ => {}
                }
                match session.handle(&msg, now(), &mut out) {
                    Some(Event::MapInfo(m)) => {
                        log::info!("map {} ({}×{})", m.name, m.width, m.height);
                        (chest, upgrade, vault_at) = (None, None, None);
                        fighter.map(m.width as i32, m.height as i32, &m.display_name, m.seed);
                    }
                    Some(Event::Joined { object_id, char_id: id }) => {
                        log::info!("joined as object {object_id}");
                        if args.visit_answer.is_some() {
                            socket.send(&bsk_proto::VisitAnswer { id: 0, answer: 255 }.into());
                            socket.send(&bsk_proto::VisitAnswer { id: 0, answer: 254 }.into());
                        }
                        if !args.vault.is_empty() {
                            vault_at = Some(Instant::now() + Duration::from_secs(2));
                        }
                        if args.ping.is_some() {
                            (pings, next_ping) = (Vec::new(), None);
                            socket.send(&bsk_proto::PingMark { kind: 255, x: 0.0, y: 0.0, z: 0.0, target_id: 0 }.into());
                        }
                        if args.linger {
                            socket.send(&bsk_proto::Grave { action: 255 }.into());
                        }
                        if args.fight {
                            fighter.joined(object_id);
                            // what the client asks for once in: the boss's damage, fame, its view
                            let asks: [ClientMessage; 4] = [
                                bsk_proto::QuestDamageSubscribe {}.into(),
                                bsk_proto::QuestDamageFullSubscribe {}.into(),
                                bsk_proto::FameStatsSubscribe {}.into(),
                                bsk_proto::ViewRadius { radius: args.view }.into(),
                            ];
                            for m in asks {
                                socket.send(&m);
                            }
                        }
                        char_id = Some(id);
                        next_say = Some(Instant::now() + Duration::from_secs(3));
                        circle = None;
                    }
                    Some(Event::Failure { error_id, description }) => {
                        break Err(format!("failure {error_id}: {description}"))
                    }
                    Some(Event::Reconnect(r)) => {
                        log::info!("reconnecting to {} (game {}{})", r.name, r.game_id,
                            if r.host.is_empty() { String::new() } else { format!(" at {}:{}", r.host, r.port) });
                        fighter.reset();
                        socket.close();
                        if !r.host.is_empty() {
                            target.host = r.host.clone();
                            target.port = r.port as u16;
                        }
                        socket = GameSocket::connect(&target);
                        last_tick = None;
                        arena_asked = false;
                        arena_open = false;
                        let (s, first) = Session::start(hello(r.game_id, r.key_time, r.key.0.clone()), join(char_id));
                        session = s;
                        out.clear();
                        socket.send(&first);
                        reconnects += 1;
                        continue;
                    }
                    None => {}
                }
                if args.wander > 0.0 && circle.is_none() && session.phase == Phase::InGame {
                    circle = Some(Instant::now());
                }
                let moved = out.iter().any(|m| matches!(m, ClientMessage::Move(_)));
                for m in out.drain(..) {
                    *sent.entry(m.name()).or_default() += 1;
                    socket.send(&m);
                }
                if let (true, true, Some(data)) = (moved, args.fight, &data) {
                    fighter.moved(data);
                }
            }
        }
    };

    log::info!("received: {received:?}");
    log::info!("sent: {sent:?}");
    if session.phase != Phase::InGame {
        return Err(result.err().unwrap_or_else(|| format!("never got into the game ({:?})", session.phase)));
    }
    result?;
    log::info!("stayed connected for {} s at {:?} ({reconnects} world changes)", args.seconds, session.position);
    socket.close();
    Ok(())
}

/// The game's XML, as the client loads it (its assets beside the bot, or the repository's).
fn load_data() -> Result<bsk_data::GameData, String> {
    let source = bsk_assets::AssetSource::locate().map_err(|e| e.to_string())?;
    let manifest = pollster::block_on(source.manifest()).map_err(|e| e.to_string())?;
    let data = pollster::block_on(bsk_data::GameData::load(&source, &manifest))?;
    log::info!("game data: {} objects ({})", data.objects.len(), source.describe());
    Ok(data)
}

fn main() {
    env_logger::Builder::from_env(env_logger::Env::default().default_filter_or("info")).init();
    let code = match parse_args().and_then(run) {
        Ok(()) => 0,
        Err(e) => {
            log::error!("{e}");
            1
        }
    };
    std::process::exit(code);
}
