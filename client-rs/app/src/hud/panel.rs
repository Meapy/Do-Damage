//! The panel beside the world: its buttons and slots, the clicks on them, the trade and the asks that share it.

use super::*;

/// The inventory page showing.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum Page {
    #[default]
    Inventory,
    Backpack,
}

/// What can be clicked that isn't a slot.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Button {
    Nexus,
    /// The Records page's Death fame: open or close its breakdown.
    DeathFame,
    /// Open the quest log.
    Quests,
    /// Open the Realm Pass.
    Pass,
    /// Open the vault window.
    Vault,
    /// Open the Track window.
    Track,
    Page(Page),
    /// Enter the portal.
    Enter(i32),
    /// Buy from the shop.
    Buy(i32),
    /// Buy it with gold instead (a closed vault chest, sold for fame or gold).
    BuyGold(i32),
    /// The NPC's button (open its window, or go to the character list).
    Npc(crate::npc::NpcKind),
    /// "I know my way", to a new player's guide.
    GuideOff,
    /// A nearby player in the party list: opens the player menu.
    Member(i32),
    /// An option of the player menu, for that player.
    Menu(MenuOpt, i32),
    /// The minimap's zoom: in (-1) or out (+1).
    Zoom(i32),
    /// The card's tab: 0 the stats, 1 the fame records.
    CardTab(usize),
    /// The compact bar's bars: open or close the character card.
    Card,
    /// Open or close the boss history; show (or hide) who hit one of its bosses.
    History,
    HistoryBoss(usize),
    /// Answer the invitation.
    InviteYes,
    InviteNo,
    /// One of our items in the trade window; Accept; Cancel.
    TradeSlot(usize),
    TradeAccept,
    TradeCancel,
    /// The Arena's votes: start the next wave; combine this many waves into the next fight.
    ArenaNext,
    ArenaPick(u8),
    /// Answer the visit request in the corner.
    VisitYes,
    VisitNo,
    /// The Crucible's warning: go through its portal after all, or not.
    CrucibleClimb(i32),
    CrucibleNotNow,
}

/// `PlayerMenu`'s options.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum MenuOpt {
    Teleport,
    GuildInvite,
    Lock,
    Unlock,
    Whisper,
    Trade,
    Party,
    Ignore,
    /// Ignore, clicked once: a second click ignores them.
    ConfirmIgnore,
    Unignore,
}

impl MenuOpt {
    pub(super) fn label(self) -> &'static str {
        match self {
            MenuOpt::Teleport => tr("Teleport"),
            MenuOpt::GuildInvite => tr("Invite to guild"),
            MenuOpt::Lock => tr("Lock"),
            MenuOpt::Unlock => tr("Unlock"),
            MenuOpt::Whisper => tr("Whisper"),
            MenuOpt::Trade => tr("Trade"),
            MenuOpt::Party => tr("Invite to party"),
            MenuOpt::Ignore => tr("Ignore"),
            MenuOpt::ConfirmIgnore => tr("Confirm ignore"),
            MenuOpt::Unignore => tr("Unignore"),
        }
    }
}

/// What the social parts of the HUD need from the game.
pub struct Social<'a> {
    pub trade: Option<&'a crate::game::Trade>,
    pub invite: Option<&'a crate::game::Invite>,
    pub locked: &'a std::collections::HashSet<String>,
    pub ignored: &'a std::collections::HashSet<String>,
    pub now: i32,
    /// The bosses we hit lately (the history at the top left).
    pub history: &'a [crate::game::BossFight],
    /// The character's fame records (`Game::fame_stats`).
    pub fame: &'a HashMap<u8, i32>,
    /// The pet out, as the Pen Keeper last told it (`Game::pet_out`), for the card's pet page.
    pub pet: Option<&'a bsk_proto::PetPen>,
    /// The Arena's votes, in the Arena (`Game::arena_votes`).
    pub arena_votes: Option<&'a bsk_proto::ArenaVotes>,
    /// What the Arena's next fight will be, shown in its vote box (`Game::arena_next`).
    pub arena_next: Option<&'a bsk_proto::ArenaRound>,
    /// Someone's /visit waiting for our answer (`Game::visit`).
    pub visit: Option<&'a crate::game::VisitAsk>,
    /// The Crucible Portal whose warning is up (`Game::crucible_ask`).
    pub crucible_ask: Option<i32>,
    /// What our death would pay now (`Game::death_fame`), for the Records page.
    pub death_fame: Option<&'a bsk_proto::DeathFame>,
}

/// A player's account id (`ACCOUNT_ID_STAT`), as the account lists hold it.
fn account_id(o: &GameObj) -> Option<String> {
    o.stat_str(38).map(str::to_owned).or_else(|| o.stat_int(38).map(|v| v.to_string()))
}

/// An ignored player's name in the nearby list.
pub const IGNORED_COLOR: u32 = color::DANGER;
/// A locked player's name in the nearby list.
pub const LOCKED_COLOR: u32 = 0xFFD24A;

/// A nearby player's name colour in the list: red when ignored, gold when locked, else as over
/// their head (`view.rs`: party, then guild), then the name colour they show in chat, then the
/// chosen name's yellow.
fn member_color(o: &GameObj, me: Option<&GameObj>, account: Option<String>, social: &Social) -> u32 {
    if account.as_ref().is_some_and(|a| social.ignored.contains(a)) {
        return IGNORED_COLOR;
    }
    if account.as_ref().is_some_and(|a| social.locked.contains(a)) {
        return LOCKED_COLOR;
    }
    let my_party = me.and_then(|m| m.stat_int(121)).filter(|&p| p > 0);
    let my_guild = me.and_then(|m| m.stat_str(62)).filter(|g| !g.is_empty());
    if my_party.is_some() && o.stat_int(121) == my_party {
        0xFFC0CB
    } else if my_guild.is_some() && o.stat_str(62) == my_guild {
        0xA6FF5D
    } else if let Some(c) = o.stat_int(114).map(|c| c as u32 & 0xFF_FFFF).filter(|&c| c != 0 && c != 0x12_3456) {
        c
    } else if o.stat_int(56).unwrap_or(0) != 0 {
        0xFCDF00
    } else {
        color::TEXT
    }
}

/// `Party.update`: up to six other players within 50 tiles, locked ones first, then nearest.
fn party_members<'a>(world: &'a World, data: &GameData, locked: &std::collections::HashSet<String>) -> Vec<&'a GameObj> {
    let Some(me) = world.player() else { return Vec::new() };
    let mut players: Vec<(bool, f64, &GameObj)> = world
        .objects
        .values()
        .filter(|o| o.id != me.id && data.objects.get(&o.object_type).is_some_and(|d| d.player))
        .map(|o| {
            let starred = account_id(o).is_some_and(|a| locked.contains(&a));
            (starred, (o.x - me.x).hypot(o.y - me.y), o)
        })
        .filter(|(starred, dist, _)| *starred || *dist <= 50.0)
        .collect();
    players.sort_by(|a, b| b.0.cmp(&a.0).then(a.1.total_cmp(&b.1)));
    players.into_iter().take(6).map(|(_, _, o)| o).collect()
}

/// The thing beside us the interact area shows (`InteractPanel`): a bag or a portal.
#[derive(Clone, Debug)]
pub struct Interact {
    pub id: i32,
    pub name: String,
    pub kind: InteractKind,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum InteractKind {
    Container,
    Portal,
    /// `SellableObject` (merchants, guild merchants, closed vault chests): what it sells (-1
    /// when it sells itself), the price and currency (0 gold, 1 fame, 2 guild fame), the rank
    /// it needs, and its price in gold besides (a closed vault chest; 0 for none).
    Shop { item: i32, price: i32, currency: i32, rank_req: i32, gold_price: i32 },
    /// An NPC with a panel (the Armoire, the guild register...), the rank it asks for, and the
    /// price it sends (the Guild Register's, 0 during a free guilds event).
    Npc { kind: crate::npc::NpcKind, rank_req: i32, price: Option<i32> },
}

/// Merchandise stats (`StatData`).
pub mod merch {
    pub const TYPE: u8 = 34;
    pub const PRICE: u8 = 36;
    pub const CURRENCY: u8 = 40;
    pub const COUNT: u8 = 42;
    pub const MINS_LEFT: u8 = 43;
    pub const DISCOUNT: u8 = 44;
    pub const RANK_REQ: u8 = 45;
    /// A closed vault chest's price in gold, beside its fame price.
    pub const GOLD_PRICE: u8 = 221;
}

/// How near the Divine Forge (or the Enchanter) its window can be opened, in tiles (the server
/// allows 5).
pub const FORGE_REACH: f64 = 3.0;

/// Whether objects of this description are sold where they stand.
pub fn is_shop(d: &ObjectDesc) -> bool {
    d.class == ObjectClass::Merchant || matches!(&d.class, ObjectClass::Other(c) if c == "GuildMerchant" || c == "ClosedVaultChest")
}

/// `GameSprite.updateNearestInteractive`: the closest bag, portal or shop within a tile (the
/// Divine Forge, four tiles wide, within `FORGE_REACH`).
pub fn interact_target(world: &World, data: &GameData) -> Option<Interact> {
    let me = world.player()?;
    world
        .objects
        .values()
        .filter_map(|o| {
            let d = data.objects.get(&o.object_type)?;
            let kind = if matches!(d.class, ObjectClass::Container | ObjectClass::OneWayContainer) {
                InteractKind::Container
            } else if matches!(d.class, ObjectClass::Portal | ObjectClass::GuildHallPortal) {
                InteractKind::Portal
            } else if is_shop(d) {
                let stat = |id: u8| o.stat_int(id).unwrap_or(0);
                let item = if d.class == ObjectClass::Merchant { o.stat_int(merch::TYPE).unwrap_or(-1) } else { -1 };
                InteractKind::Shop {
                    item,
                    price: stat(merch::PRICE),
                    currency: stat(merch::CURRENCY),
                    rank_req: stat(merch::RANK_REQ),
                    gold_price: stat(merch::GOLD_PRICE),
                }
            } else if let Some(kind) = match &d.class {
                ObjectClass::Other(c) => crate::npc::NpcKind::of_class(c),
                _ => None,
            } {
                InteractKind::Npc { kind, rank_req: o.stat_int(merch::RANK_REQ).unwrap_or(0), price: o.stat_int(merch::PRICE) }
            } else {
                return None;
            };
            // only on our floor (stacked floors)
            if !world.on_my_floor(o) {
                return None;
            }
            let dist = (o.x - me.x).hypot(o.y - me.y);
            let big = matches!(kind, InteractKind::Npc { kind: crate::npc::NpcKind::Forge | crate::npc::NpcKind::Enchanter | crate::npc::NpcKind::ChampionsBoard, .. });
            // the statues fill their squares: reach them from beside
            let statue = matches!(kind, InteractKind::Npc { kind: crate::npc::NpcKind::ChampionStatue, .. });
            // a guide walks up to us, so anything else in reach comes before it
            let guide = matches!(kind, InteractKind::Npc { kind: crate::npc::NpcKind::Guide, .. });
            // a portal sunk into the floor is entered from anywhere on it
            let reach = if big { FORGE_REACH } else if statue { 1.6 } else if guide { 2.0 } else { (d.ground_size / 2.0 * 0.9).max(1.0) };
            (dist < reach).then_some((if guide { dist + 100.0 } else { dist }, o, d, kind))
        })
        .min_by(|a, b| a.0.total_cmp(&b.0))
        .map(|(_, o, d, kind)| Interact {
            id: o.id,
            // Bags and shops by their type's name (or the item's), portals by their name.
            name: match kind {
                // Bags by kind: "Loot Bag", not "Loot Bag 0" (the tier the id carries).
                InteractKind::Container => d.display_id.trim_end_matches(|c: char| c.is_ascii_digit()).trim_end().to_owned(),
                InteractKind::Npc { .. } => d.display_id.clone(),
                InteractKind::Shop { item, .. } if item > 0 => {
                    data.objects.get(&(item as u16)).map_or_else(|| d.display_id.clone(), |i| i.display_id.clone())
                }
                InteractKind::Shop { .. } => d.display_id.clone(),
                InteractKind::Portal => o.name().map(crate::content::object_name).unwrap_or_else(|| d.display_id.clone()),
            },
            kind,
        })
}

/// A price as text: "120 gold".
pub fn price_text(price: i32, currency: i32) -> String {
    match currency {
        1 => tn!(price, "{n} fame|{n} fame"),
        2 => tn!(price, "{n} guild fame|{n} guild fame"),
        _ => tn!(price, "{n} gold|{n} gold"),
    }
}

/// HUD state kept between frames.
#[derive(Default)]
pub struct HudState {
    pub page: Page,
    /// A slot pressed but not yet dragged, and where the press was.
    press: Option<(Slot, (f64, f64))>,
    /// The slot whose item is being dragged.
    pub drag: Option<Slot>,
    /// The last click on a slot, for double clicks.
    last_click: Option<(i32, u8, i32)>,
    /// The player menu: for whom, and where it opened.
    pub(super) menu: Option<(i32, (f32, f32))>,
    /// Ignore was clicked in the player menu for this player: the option now asks to confirm.
    pub(super) ignore_asked: Option<i32>,
    /// A player's card kept open by a right-click, so their gear can be looked over: whose, and
    /// where it was opened.
    pinned: Option<(i32, (f64, f64))>,
    /// Which of the minimap's zoom levels (`MiniMap.zoomIndex`): 0 is the closest.
    pub minimap_zoom: usize,
    /// The option hides the Lantern Company: off the minimap too.
    pub hide_adventurers: bool,
    /// The key bound to the Nexus, for its button (empty by touch: the picture alone).
    pub nexus_key: String,
    /// The key bound to the quest log, and how many of its rewards wait, for its button.
    pub quests_key: String,
    pub quests_ready: usize,
    /// The Realm Pass while a season runs (its tier, what waits), and its key.
    pub pass: Option<crate::pass::HudPass>,
    pub pass_key: String,
    /// The key bound to the Track window, for its button's hint, and the land we're in, named at
    /// the minimap's foot.
    pub track_key: String,
    pub land: Option<String>,
    /// We're in a vault: the vault window's button shows.
    pub in_vault: bool,
    /// The key bound to Interact, for the portal's Enter button.
    pub interact_key: String,
    /// The key that switches between the inventory and the backpack, shown on their tabs.
    pub tabs_key: String,
    /// The keys bound to the health and magic potions, for their stacks.
    pub potion_keys: [String; 2],
    /// The boss history is open, and which boss in it shows everyone who hit it; how far down the
    /// top left its button sat when last drawn (under the boss and the realm's events).
    pub history_open: bool,
    pub history_y: f32,
    pub history_pick: Option<usize>,
    /// The character card's tab: 0 the stats, 1 the fame records, 2 the pet (`CARD_PET`).
    pub card_tab: usize,
    /// The Records' Death fame breakdown is open (`draw_death_fame`).
    pub death_fame_open: bool,
    /// The compact bar's character card is open (`Layout::compact`).
    pub card_open: bool,
    /// What the interact area shows (its object's id) and since when (`see_interact`).
    interact_seen: Option<(i32, i32)>,
}

impl HudState {
    /// Note what the interact area shows this frame, so its buttons wait until it has shown
    /// for a moment (`INTERACT_SETTLE_MS`).
    pub fn see_interact(&mut self, id: Option<i32>, now: i32) {
        if id != self.interact_seen.map(|(seen, _)| seen) {
            self.interact_seen = id.map(|id| (id, now));
        }
    }

    /// The interact area has shown this object long enough for its buttons to be clicked.
    fn interact_settled(&self, id: i32, now: i32) -> bool {
        self.interact_seen.is_some_and(|(seen, since)| seen == id && now - since >= INTERACT_SETTLE_MS)
    }
}

/// What the player did on the HUD.
#[derive(Clone, Copy, Debug)]
pub enum Action {
    Swap(Slot, Slot),
    /// Double click: equip it, or use it (`equipOrUseInventory`); from a bag, take it.
    EquipOrUse(Slot),
    /// Shift-click: use it.
    Use(Slot),
    /// Dragged onto the world.
    Drop(Slot),
    /// Dragged from a bag onto the panel: into the first free slot.
    Take(Slot),
    /// A health or magic potion into its stack (`addToPotionStack`).
    Stack(Slot),
    Button(Button),
}

/// Everything clickable on the panel this frame.
pub struct Panel {
    pub slots: Vec<Slot>,
    pub(super) buttons: Vec<(Button, [f32; 4])>,
    pub interact: Option<Interact>,
    pub(super) has_backpack: bool,
    /// A shop's merchandise icon (for its tooltip), and the item.
    pub(super) shop_icon: Option<([f32; 4], i32)>,
    /// The trade window and the player menu, when up (clicks inside them stay there).
    trade_rect: Option<[f32; 4]>,
    pub(super) menu_rect: Option<[f32; 4]>,
    /// The player card kept open (`HudState::pinned`): whose, and where it is.
    pub(super) pinned: Option<(i32, [f32; 4])>,
    /// The nearby players listed (id, name, level, the name's colour), and the invitation shown.
    members: Vec<(i32, String, i32, u32)>,
    /// Other players on the minimap: id, name, where.
    minimap_players: Vec<(i32, String, (f32, f32))>,
    /// The Lantern Company's NPCs on it, at its edge when they're out of it.
    pub(super) minimap_company: Vec<(i32, String, (f32, f32))>,
    minimap: Option<MiniView>,
    /// The boss history's button and list, when they show.
    history: Vec<[f32; 4]>,
}

const DOUBLE_CLICK_MS: i32 = 350;

/// How long the interact area shows a portal, shop or NPC before its button can be clicked.
/// The area changes under the mouse (a bag emptied by drinking from it goes, and the portal
/// under it shows instead), and a click meant for the bag mustn't press the button that
/// takes its place: longer than a double click.
const INTERACT_SETTLE_MS: i32 = 500;

impl Panel {
    /// Where the minimap shows the world this frame (the realm's events are marked on it).
    pub fn minimap(&self) -> Option<MiniView> {
        self.minimap
    }

    pub fn new(lay: &Layout, world: &World, data: &GameData, state: &HudState, social: &Social) -> Self {
        let page = state.page;
        let mut panel = Panel {
            slots: Vec::new(),
            buttons: Vec::new(),
            interact: None,
            has_backpack: false,
            shop_icon: None,
            trade_rect: None,
            menu_rect: None,
            pinned: None,
            members: Vec::new(),
            minimap_players: Vec::new(),
            minimap_company: Vec::new(),
            minimap: None,
            history: Vec::new(),
        };
        let Some(me) = world.player() else { return panel };
        let item = |o: &GameObj, slot: u8| o.stat_int(slot_stat(slot)).unwrap_or(-1);
        let s = lay.s;
        let types = class_slot_types(data.objects.get(&me.object_type));
        let equip = lay.equip_box();
        for i in 0..4u8 {
            let t = types.get(i as usize).copied().unwrap_or(0);
            panel.slots.push(Slot {
                owner: me.id,
                index: i,
                item: item(me, i),
                kind: SlotKind::Equip(t),
                imprints: slot_imprints(me, i),
                corruption: slot_corruption(me, i),
                reversed: slot_reversed(me, i),
                doses: slot_doses(me, i),
                shiny: slot_shiny(me, i),
                rect: grid_slot(equip, s, 4, i as u32),
            });
        }
        panel.has_backpack = me.stat_int(stat::HAS_BACKPACK).unwrap_or(0) != 0;
        let page = if panel.has_backpack { page } else { Page::Inventory };
        let first = if page == Page::Backpack { 12 } else { 4 };
        for i in 0..8u8 {
            panel.slots.push(Slot {
                owner: me.id,
                index: first + i,
                item: item(me, first + i),
                kind: SlotKind::Inventory(i + 1),
                imprints: slot_imprints(me, first + i),
                corruption: slot_corruption(me, first + i),
                reversed: slot_reversed(me, first + i),
                doses: slot_doses(me, first + i),
                shiny: slot_shiny(me, first + i),
                rect: grid_slot(lay.inventory_box(), s, 4, i as u32),
            });
        }
        // The tabs always show; the backpack's does nothing until there is one.
        panel.buttons.push((Button::Page(Page::Inventory), lay.tab(0)));
        panel.buttons.push((Button::Page(Page::Backpack), lay.tab(1)));
        for (k, (potion, slot_id)) in POTIONS.iter().enumerate() {
            let count = me.stat_int(if k == 0 { stat::HEALTH_POTION_STACK } else { stat::MAGIC_POTION_STACK }).unwrap_or(0);
            panel.slots.push(Slot {
                owner: me.id,
                index: *slot_id,
                item: *potion,
                kind: SlotKind::Potion(count),
                imprints: [0; 4],
                corruption: [0; 4],
                reversed: false,
                doses: None,
                shiny: false,
                rect: grid_slot(lay.potion_box(), s, 2, k as u32),
            });
        }
        panel.buttons.push((Button::Nexus, lay.nexus_button()));
        panel.buttons.push((Button::Quests, lay.quests_button(state.in_vault, state.pass.is_some())));
        if state.pass.is_some() {
            panel.buttons.push((Button::Pass, lay.pass_button(state.in_vault)));
        }
        if state.in_vault {
            panel.buttons.push((Button::Vault, lay.vault_button()));
        }
        // The boss history's button, under whatever else is at the top left (where it was drawn).
        {
            let hl = history_layout(lay, social.history, state, state.history_y);
            panel.history = hl.areas();
            panel.buttons.extend(hl.buttons);
        }
        // The Arena's votes under its wave box, while they're open (the box counts as the HUD's,
        // as the boss history does, so clicks on it don't shoot).
        if let Some(v) = social.arena_votes.filter(|v| v.open) {
            let al = arena_vote_layout(lay, v, social.arena_next.is_some());
            panel.history.push(al.frame);
            if !v.starting {
                panel.buttons.push((Button::ArenaNext, al.next));
            }
            for (k, r) in al.picks {
                if k <= v.max_combine {
                    panel.buttons.push((Button::ArenaPick(k), r));
                }
            }
        }
        // The Crucible's warning in the middle, its box the HUD's too.
        if let Some(id) = social.crucible_ask {
            let (frame, climb, not_now) = crate::crucible::ask_layout(lay);
            panel.history.push(frame);
            panel.buttons.push((Button::CrucibleClimb(id), climb));
            panel.buttons.push((Button::CrucibleNotNow, not_now));
        }
        // The visit request in the corner: its box counts as the HUD's, so clicks on it never shoot.
        if social.visit.is_some() {
            let vl = visit_layout(lay);
            panel.history.push(vl.frame);
            panel.buttons.push((Button::VisitYes, vl.yes));
            panel.buttons.push((Button::VisitNo, vl.no));
        }
        let card_shown = !lay.compact || state.card_open;
        if lay.compact {
            // the bars open and close the card
            panel.buttons.push((Button::Card, lay.bars_box()));
        }
        for i in (0..CARD_TABS).filter(|_| card_shown) {
            panel.buttons.push((Button::CardTab(i), lay.card_tab(i)));
        }
        if state.card_tab == CARD_RECORDS && card_shown {
            panel.buttons.push((Button::DeathFame, lay.death_fame_button()));
            // the breakdown counts as the HUD's, so clicks on it never shoot
            if state.death_fame_open {
                panel.history.push(lay.death_fame_panel());
            }
        }
        // The minimap: zoom buttons in its corner, and the players on it.
        let mini = MiniView::new(lay, world, me, state.minimap_zoom);
        // (a phone's open card covers it, and its buttons)
        let covered = lay.card_over().is_some();
        panel.minimap = (!covered).then_some(mini);
        let mb = lay.minimap_box();
        // in its top right corner; beside the compact bar, under it and big enough for a finger
        // (the map itself turns the view by touch)
        if covered {
        } else if lay.compact {
            let [out, into] = lay.zoom_under();
            panel.buttons.push((Button::Zoom(-1), out));
            panel.buttons.push((Button::Zoom(1), into));
            panel.buttons.push((Button::Track, lay.track_under()));
        } else {
            panel.buttons.push((Button::Zoom(-1), [mb[0] + mb[2] - 29.0 * s, mb[1] + 11.0 * s, 18.0 * s, 18.0 * s]));
            panel.buttons.push((Button::Zoom(1), [mb[0] + mb[2] - 29.0 * s, mb[1] + 31.0 * s, 18.0 * s, 18.0 * s]));
            panel.buttons.push((Button::Track, [mb[0] + mb[2] - 29.0 * s, mb[1] + 53.0 * s, 18.0 * s, 18.0 * s]));
        }
        for o in world.objects.values().filter(|_| !covered) {
            let Some(desc) = data.objects.get(&o.object_type) else { continue };
            let (px, py) = mini.to_map(o.x, o.y);
            if crate::view::on_minimap(desc, !state.hide_adventurers) {
                let ([x0, y0, side, _], d) = (mini.rect, 4.0 * s);
                let at = (px.clamp(x0 + d, x0 + side - d), py.clamp(y0 + d, y0 + side - d));
                panel.minimap_company.push((o.id, desc.display_id.clone(), at));
                continue;
            }
            if o.id == me.id || !desc.player {
                continue;
            }
            if inside(mini.rect, (px as f64, py as f64)) {
                panel.minimap_players.push((o.id, o.name().unwrap_or("?").to_owned(), (px, py)));
            }
        }
        // InteractPanel: a bag's eight slots, or a portal's Enter button, in its box.
        let ib = lay.interact_box();
        let ia = |x: f32, y: f32, w: f32, h: f32| within(ib, s, x, y, w, h);
        panel.interact = interact_target(world, data);
        if let Some(target) = &panel.interact {
            if target.kind == InteractKind::Container {
                if let Some(bag) = world.objects.get(&target.id) {
                    for i in 0..8u8 {
                        panel.slots.push(Slot {
                            owner: bag.id,
                            index: i,
                            item: item(bag, i),
                            kind: SlotKind::Container,
                            imprints: slot_imprints(bag, i),
                            corruption: slot_corruption(bag, i),
                            reversed: slot_reversed(bag, i),
                            doses: slot_doses(bag, i),
                            shiny: slot_shiny(bag, i),
                            rect: grid_slot(ib, s, 4, i as u32),
                        });
                    }
                }
            } else if target.kind == InteractKind::Portal {
                panel.buttons.push((Button::Enter(target.id), ia(32.0, 42.0, 120.0, 34.0)));
            } else if let InteractKind::Npc { kind, rank_req, price } = target.kind {
                if kind == crate::npc::NpcKind::Guide {
                    panel.buttons.push((Button::Npc(kind), ia(8.0, 52.0, 70.0, 34.0)));
                    panel.buttons.push((Button::GuideOff, ia(82.0, 52.0, 94.0, 34.0)));
                } else if crate::npc::interact_text(kind, me, rank_req, price).1.is_some() {
                    panel.buttons.push((Button::Npc(kind), ia(8.0, 52.0, 168.0, 34.0)));
                }
            } else {
                if let InteractKind::Shop { gold_price: 1.., .. } = target.kind {
                    // for fame or for gold, one above the other
                    panel.buttons.push((Button::Buy(target.id), ia(60.0, 32.0, 116.0, 27.0)));
                    panel.buttons.push((Button::BuyGold(target.id), ia(60.0, 63.0, 116.0, 27.0)));
                } else {
                    panel.buttons.push((Button::Buy(target.id), ia(60.0, 48.0, 116.0, 32.0)));
                }
                if let InteractKind::Shop { item, .. } = target.kind {
                    panel.shop_icon = Some((ia(8.0, 30.0, 46.0, 46.0), item));
                }
            }
        } else if social.invite.is_some() {
            // An invitation waits in the interact area (TradeRequestPanel, PartyInvitePanel...).
            panel.buttons.push((Button::InviteYes, ia(8.0, 56.0, 82.0, 30.0)));
            panel.buttons.push((Button::InviteNo, ia(94.0, 56.0, 82.0, 30.0)));
        } else {
            // PartyPanel: the players around us, as many as fit with room for their characters.
            let members: Vec<_> = party_members(world, data, social.locked).into_iter().take(MEMBER_ROWS).collect();
            let block = MEMBER_PITCH * members.len() as f32 - (MEMBER_PITCH - MEMBER_ROW_H);
            let top = MEMBER_TOP + ((GRID8.1 - MEMBER_TOP) - block).max(0.0) / 2.0;
            for (i, o) in members.into_iter().enumerate() {
                let name = o.name().unwrap_or("?").to_owned();
                let tint = member_color(o, world.player(), account_id(o), social);
                panel.members.push((o.id, name, o.stat_int(stat::LEVEL).unwrap_or(0), tint));
                panel.buttons.push((Button::Member(o.id), ia(4.0, top + MEMBER_PITCH * i as f32, 176.0, MEMBER_ROW_H)));
            }
        }

        // The trade window, in the middle of the view.
        if let Some(trade) = social.trade {
            let s = lay.s;
            let (w, h) = (440.0 * s, (trade_slots_bottom(trade) + 82.0) * s);
            let r = [(lay.view_w() - w) / 2.0, (lay.h - h) / 2.0, w, h];
            panel.trade_rect = Some(r);
            for i in 0..trade.mine.len().min(TRADE_SLOTS) {
                panel.buttons.push((Button::TradeSlot(i), trade_slot_rect(r, r[0] + 20.0 * s, i, s)));
            }
            panel.buttons.push((Button::TradeCancel, [r[0] + r[2] - 252.0 * s, r[1] + r[3] - 52.0 * s, 110.0 * s, 36.0 * s]));
            panel.buttons.push((Button::TradeAccept, [r[0] + r[2] - 130.0 * s, r[1] + r[3] - 52.0 * s, 110.0 * s, 36.0 * s]));
        }

        // The player menu, where it was opened.
        if let Some((id, at)) = state.menu {
            if let (Some(p), Some(me)) = (world.objects.get(&id), world.player()) {
                let mut opts = vec![MenuOpt::Teleport];
                let npc = !data.objects.get(&p.object_type).is_some_and(|d| d.player);
                let my_rank = me.stat_int(63).unwrap_or(0);
                if !npc && my_rank >= 20 && p.stat_str(62).unwrap_or("").is_empty() {
                    opts.push(MenuOpt::GuildInvite);
                }
                let acc = account_id(p);
                if !npc {
                    opts.push(if acc.as_ref().is_some_and(|a| social.locked.contains(a)) { MenuOpt::Unlock } else { MenuOpt::Lock });
                    opts.extend([MenuOpt::Whisper, MenuOpt::Trade, MenuOpt::Party]);
                    opts.push(if acc.as_ref().is_some_and(|a| social.ignored.contains(a)) {
                        MenuOpt::Unignore
                    } else if state.ignore_asked == Some(id) {
                        MenuOpt::ConfirmIgnore
                    } else {
                        MenuOpt::Ignore
                    });
                }
                let s = lay.s;
                let (w, row) = (160.0 * s, 28.0 * s);
                let h = row * opts.len() as f32 + 34.0 * s;
                let x = at.0.min(lay.w - w - 4.0).max(4.0);
                let y = at.1.min(lay.h - h - 4.0).max(4.0);
                panel.menu_rect = Some([x, y, w, h]);
                for (i, o) in opts.into_iter().enumerate() {
                    panel.buttons.push((Button::Menu(o, id), [x + 6.0 * s, y + 30.0 * s + i as f32 * row, w - 12.0 * s, row - 2.0 * s]));
                }
            }
        }
        if let Some((id, at)) = state.pinned {
            if let Some(p) = world.objects.get(&id) {
                panel.pinned = Some((id, player_card_rect(lay, p, at)));
            }
        }
        panel
    }

    /// The players on the minimap within a few pixels of `pos` (`MiniMap`'s tooltip).
    pub(super) fn minimap_players_at(&self, pos: (f64, f64), s: f32) -> Vec<&(i32, String, (f32, f32))> {
        let reach = 6.0 * s;
        self.minimap_players
            .iter()
            .filter(|(_, _, (x, y))| (*x - pos.0 as f32).abs() <= reach && (*y - pos.1 as f32).abs() <= reach)
            .collect()
    }

    /// The Lantern Company's NPCs on the minimap under `pos`, the nearest it first.
    pub(super) fn minimap_company_at(&self, pos: (f64, f64), s: f32) -> Vec<&(i32, String, (f32, f32))> {
        let off = |(x, y): (f32, f32)| (x - pos.0 as f32).abs().max((y - pos.1 as f32).abs());
        let mut near: Vec<_> = self.minimap_company.iter().filter(|c| off(c.2) <= 6.0 * s).collect();
        near.sort_by(|a, b| off(a.2).total_cmp(&off(b.2)));
        near
    }

    /// The HUD's boxes over the world: the bar's, and the lists and windows it shows.
    pub fn hud_rects(&self, lay: &Layout) -> Vec<[f32; 4]> {
        lay.hud_boxes().chain(self.history.iter().copied()).chain(self.zoom_rects()).collect()
    }

    /// The minimap's zoom and Track buttons (under it, beside the compact bar, off the panel).
    fn zoom_rects(&self) -> impl Iterator<Item = [f32; 4]> + '_ {
        self.buttons.iter().filter(|(b, _)| matches!(b, Button::Zoom(_) | Button::Track)).map(|(_, r)| *r)
    }

    /// Whether a screen point is on the HUD (not the world).
    pub fn on_hud(&self, lay: &Layout, pos: (f64, f64)) -> bool {
        lay.on_panel(pos.0, pos.1) || self.history.iter().any(|r| inside(*r, pos)) || self.zoom_rects().any(|r| inside(r, pos))
    }

    pub fn slot_at(&self, pos: (f64, f64)) -> Option<Slot> {
        self.slots.iter().find(|s| inside(s.rect, pos)).copied()
    }

    pub(super) fn button_at(&self, pos: (f64, f64)) -> Option<Button> {
        self.buttons.iter().find(|(_, r)| inside(*r, pos)).map(|(b, _)| *b)
    }

    /// The right button went down at `pos`: on a nearby player (in the list, or alone under the
    /// mouse on the minimap) it keeps their card open, so their gear can be hovered; on them again,
    /// or off the card, it closes it. True if the HUD took it.
    pub fn right_click(&self, state: &mut HudState, lay: &Layout, pos: (f64, f64)) -> bool {
        let id = match (self.button_at(pos), self.minimap_players_at(pos, lay.s).as_slice()) {
            (Some(Button::Member(id)), _) => Some(id),
            (_, [(id, _, _)]) => Some(*id),
            _ => None,
        };
        if let Some(id) = id {
            state.pinned = if state.pinned.is_some_and(|(p, _)| p == id) { None } else { Some((id, pos)) };
            return true;
        }
        if self.pinned.is_some_and(|(_, r)| inside(r, pos)) {
            return true;
        }
        state.pinned = None;
        false
    }

    /// The left button went down at `pos`. True if the HUD took it (so the game doesn't fire).
    pub fn press(&self, state: &mut HudState, lay: &Layout, pos: (f64, f64), shift: bool, now: i32, actions: &mut Vec<Action>) -> bool {
        // The card kept open keeps its clicks; a click anywhere else closes it.
        if let Some((_, r)) = self.pinned {
            if inside(r, pos) {
                return true;
            }
            state.pinned = None;
        }
        // The player menu: an option, or a click anywhere else closes it.
        if let Some(r) = self.menu_rect {
            // Only the menu's own options: it lies over the panel's buttons.
            let option = self.buttons.iter().find(|(b, r)| matches!(b, Button::Menu(..)) && inside(*r, pos));
            // Ignore asks first: the menu stays open, the option asking to confirm.
            if let Some((Button::Menu(MenuOpt::Ignore, id), _)) = option {
                state.ignore_asked = Some(*id);
                return true;
            }
            state.menu = None;
            state.ignore_asked = None;
            if let Some((b, _)) = option {
                let b = match *b {
                    Button::Menu(MenuOpt::ConfirmIgnore, id) => Button::Menu(MenuOpt::Ignore, id),
                    b => b,
                };
                actions.push(Action::Button(b));
            }
            return inside(r, pos) || self.on_hud(lay, pos);
        }
        // The trade window keeps its clicks.
        if let Some(r) = self.trade_rect {
            if inside(r, pos) {
                let hit = self.buttons.iter().find(|(b, br)| {
                    matches!(b, Button::TradeSlot(_) | Button::TradeAccept | Button::TradeCancel) && inside(*br, pos)
                });
                if let Some((b, _)) = hit {
                    actions.push(Action::Button(*b));
                }
                return true;
            }
        }
        if let Some(Button::Member(id)) = self.button_at(pos) {
            state.menu = Some((id, (pos.0 as f32, pos.1 as f32)));
            return true;
        }
        if let Some(Button::Zoom(d)) = self.button_at(pos) {
            state.minimap_zoom = (state.minimap_zoom as i32 + d).max(0) as usize;
            return true;
        }
        match self.button_at(pos) {
            Some(Button::History) => {
                state.history_open = !state.history_open;
                return true;
            }
            Some(Button::Card) => {
                state.card_open = !state.card_open;
                return true;
            }
            Some(Button::CardTab(i)) => {
                state.card_tab = i;
                state.death_fame_open &= i == CARD_RECORDS;
                return true;
            }
            Some(Button::DeathFame) => {
                state.death_fame_open = !state.death_fame_open;
                return true;
            }
            Some(Button::HistoryBoss(i)) => {
                state.history_pick = if state.history_pick == Some(i) { None } else { Some(i) };
                return true;
            }
            _ => {}
        }
        // A player on the minimap: their menu.
        if let Some((id, _, _)) = self.minimap_players_at(pos, lay.s).first() {
            state.menu = Some((*id, (pos.0 as f32, pos.1 as f32)));
            return true;
        }
        // One of the Company's: theirs, which only teleports.
        if let Some((id, _, _)) = self.minimap_company_at(pos, lay.s).first() {
            state.open_menu(*id, pos);
            return true;
        }
        if let Some(slot) = self.slot_at(pos) {
            if slot.item > 0 {
                if shift {
                    actions.push(Action::Use(slot));
                } else if state.last_click.is_some_and(|(o, i, t)| o == slot.owner && i == slot.index && now - t < DOUBLE_CLICK_MS) {
                    let stackable = POTIONS.iter().any(|p| p.0 == slot.item) && !matches!(slot.kind, SlotKind::Potion(_) | SlotKind::Shop);
                    actions.push(if stackable { Action::Stack(slot) } else { Action::EquipOrUse(slot) });
                    state.last_click = None;
                } else {
                    state.last_click = Some((slot.owner, slot.index, now));
                    state.press = Some((slot, pos));
                }
            }
            return true;
        }
        if let Some(button) = self.button_at(pos) {
            if let Button::Page(p) = button {
                state.page = p;
            }
            // The interact area's buttons only once it has settled on what it shows.
            if matches!(button, Button::Enter(_) | Button::Buy(_) | Button::BuyGold(_) | Button::Npc(_) | Button::GuideOff)
                && !self.interact.as_ref().is_some_and(|t| state.interact_settled(t.id, now))
            {
                return true;
            }
            actions.push(Action::Button(button));
            return true;
        }
        self.on_hud(lay, pos)
    }

    /// The mouse moved: a press becomes a drag once it has gone a few pixels.
    pub fn moved(&self, state: &mut HudState, pos: (f64, f64)) {
        // The player whose card was kept open has gone.
        if self.pinned.is_none() {
            state.pinned = None;
        }
        if let Some((slot, from)) = state.press {
            if (pos.0 - from.0).hypot(pos.1 - from.1) > 4.0 {
                state.drag = Some(slot);
                state.press = None;
            }
        }
    }

    /// The left button came up at `pos`.
    pub fn release(&self, state: &mut HudState, lay: &Layout, data: &GameData, pos: (f64, f64), actions: &mut Vec<Action>) {
        state.press = None;
        let Some(from) = state.drag.take() else { return };
        if let Some(to) = self.slot_at(pos) {
            if to.is(&from) {
                return;
            }
            if let SlotKind::Potion(_) = to.kind {
                if from.item == to.item && !matches!(from.kind, SlotKind::Potion(_) | SlotKind::Shop) {
                    actions.push(Action::Stack(from));
                }
                return;
            }
            if let SlotKind::Potion(count) = from.kind {
                if count > 0 && to.item <= 0 && matches!(to.kind, SlotKind::Inventory(_)) {
                    actions.push(Action::Swap(from, to));
                }
                return;
            }
            let fits = can_hold(data, to.kind, from.item) && can_hold(data, from.kind, to.item);
            if fits {
                actions.push(Action::Swap(from, to));
            }
        } else if !self.on_hud(lay, pos) {
            if from.kind != SlotKind::Container {
                actions.push(Action::Drop(from));
            }
        } else if from.kind == SlotKind::Container {
            actions.push(Action::Take(from));
        }
    }
}

/// The bar down the right: the minimap, bars and character card at the top; the Nexus
/// button, equipment, tabs and potions, inventory and interact area at the foot.
#[allow(clippy::too_many_arguments)]
pub fn draw_panel(ui: &mut Ui, lay: &Layout, world: &World, colors: &mut MapColors, panel: &Panel, state: &HudState, social: &Social, mouse: (f64, f64), ability_cooldown_ms: i32) {
    let s = lay.s;
    let Some(me) = world.player() else { return };

    // The bar down the right, one piece, its sections divided.
    let mb = lay.minimap_box();
    group(ui, &[lay.column()], s);
    let col = lay.column();
    let (div_x, div_w) = (col[0] + 8.0 * s, col[2] - 16.0 * s);
    if lay.compact {
        // the minimap in its own box beside the bar; the bars above the bar's foot
        group(ui, &[mb], s);
        let bars = lay.bars_box();
        divider(ui, div_x, bars[1] + bars[3] + GAP * s / 2.0, div_w, 0.0, s);
    } else {
        divider(ui, div_x, lay.card_box()[1] - GAP * s / 2.0, div_w, 0.0, s);
    }
    let mini = panel.minimap.unwrap_or_else(|| MiniView::new(lay, world, me, state.minimap_zoom));
    draw_minimap(ui, lay, world, colors, &mini);
    // A square map in the corner, edged where it meets the screen's middle.
    let line = s.max(1.0);
    ui.rect(mini.rect[0], mini.rect[1], line, mini.rect[3], color::BORDER_HI, 1.0);
    ui.rect(mini.rect[0], mini.rect[1] + mini.rect[3] - line, mini.rect[2], line, color::BORDER_HI, 1.0);
    // Where we are, at the minimap's foot: the land's name in the realm, else the map's.
    if !world.name.is_empty() {
        let size = lay.font(11.0);
        let [mx, my, mw, mh] = mini.rect;
        let name = state.land.clone().unwrap_or_else(|| crate::content::object_name(&world.name));
        ui.label_fit(&name, mx + 5.0 * s, my + mh - size * 1.3 - 2.0 * s, mw - 10.0 * s, size, true, color::TEXT);
    }
    // Zoom in and out, in the corner.
    let levels = minimap_levels(world).len();
    for (button, r) in &panel.buttons {
        let Button::Zoom(d) = button else { continue };
        let usable = if *d < 0 { state.minimap_zoom > 0 } else { state.minimap_zoom + 1 < levels };
        let over = usable && inside(*r, mouse);
        theme::fill(ui.renderer, *r, 4.0 * s, if over { color::CHIP_HI } else { color::CHIP }, if usable { 0.9 } else { 0.45 });
        let label = if *d < 0 { "+" } else { "-" };
        let size = lay.font(if lay.compact { 20.0 } else { 13.0 });
        ui.label_mid(*r, label, size, true, if usable { color::TEXT } else { color::TEXT_MUTED });
    }
    // The Track window's, under them.
    for (_, r) in panel.buttons.iter().filter(|(b, _)| *b == Button::Track) {
        theme::fill(ui.renderer, *r, 4.0 * s, if inside(*r, mouse) { color::CHIP_HI } else { color::CHIP }, 0.9);
        crate::track::target(ui, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, r[3] * 0.3, 0.0, color::TEXT);
    }

    // The bars under it, and the character card under them.
    draw_bars(ui, lay, me, lay.bars_box());
    let card_shown = !lay.compact || state.card_open;
    if lay.compact && state.card_open {
        group(ui, &[lay.card_box()], s);
    }
    if card_shown {
        draw_card(ui, lay, me, state.card_tab, social, mouse);
    }
    if card_shown && state.card_tab == CARD_RECORDS && state.death_fame_open {
        draw_death_fame(ui, lay, social.death_fame, mouse);
    }

    // The bar's foot, from the top: the Nexus button, the equipment, the tabs and potions, the
    // inventory, the interact area.
    let (row, inv, ib, equip) = (lay.bottom_row(), lay.inventory_box(), lay.interact_box(), lay.equip_box());
    for y in [equip[1], row[1], inv[1], ib[1]] {
        divider(ui, div_x, y - GAP * s / 2.0, div_w, 0.0, s);
    }

    // The inventory and backpack tabs: a bag and the backpack, the page showing edged in the
    // accent; the backpack's dim until there is one. Their tooltip shows the key that switches.
    let page = if panel.has_backpack { state.page } else { Page::Inventory };
    for (i, p) in [Page::Inventory, Page::Backpack].into_iter().enumerate() {
        let r = lay.tab(i);
        let usable = p == Page::Inventory || panel.has_backpack;
        let edge = (p == page).then_some(color::ACCENT);
        let hover = usable && inside(r, mouse);
        ui.slot_box(r, edge, hover, s);
        ui.item_icon(TAB_ICONS[i], 50, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, s);
        if !usable {
            theme::fill(ui.renderer, r, 4.0 * s, 0x000000, 0.6);
        }
    }

    // The interact area: a bag's slots in it, the rest placed in it; something there warms it.
    let iy = |y: f32| ib[1] + y * s;
    let centred = |w: f32| ib[0] + (ib[2] - w) / 2.0;
    let warm_box = |ui: &mut Ui, edge: f32| {
        let line = s.max(1.0);
        let r = [ib[0] + line, ib[1] + line, ib[2] - 2.0 * line, ib[3] - 2.0 * line];
        theme::rounded(ui.renderer, r, 0.0, (color::WARM_TOP, 0.75), (color::WARM_BOTTOM, 0.75));
        theme::fill(ui.renderer, [r[0] + 8.0 * s, r[1], r[2] - 16.0 * s, (2.0 * s).max(1.0)], s, color::ACCENT, edge);
    };
    if panel.interact.is_some() {
        warm_box(ui, 0.55);
    }
    let hover_target = if state.drag.is_some() { panel.slot_at(mouse) } else { None };
    for slot in &panel.slots {
        let dragged = state.drag.is_some_and(|d| d.is(slot));
        let target = hover_target.is_some_and(|h| h.is(slot));
        let cooldown = if !dragged && slot.item > 0 {
            equipment_cooldown(me, ui.data, slot, social.now, ability_cooldown_ms)
        } else {
            None
        };
        draw_slot(ui, lay, slot, dragged, target, inside(slot.rect, mouse), &state.potion_keys, cooldown);
    }

    // Nothing to interact with: the invitation, or the players around us.
    if panel.interact.is_none() {
        if let Some(invite) = social.invite {
            warm_box(ui, 0.7);
            let (title, detail) = match invite {
                crate::game::Invite::Trade { name } => (name.clone(), tr("wants to trade with you").to_owned()),
                crate::game::Invite::Party { name, .. } => (name.clone(), tr("invites you to a party").to_owned()),
                crate::game::Invite::Guild { name, guild } => (name.clone(), tf!("invites you to {guild}", guild)),
            };
            let size = lay.font(14.0);
            let tw = ui.measure(&title, size, true);
            ui.label(&title, centred(tw), iy(12.0), size, true, color::ACCENT_HI);
            let small = lay.font(11.0);
            let dw = ui.measure(&detail, small, false);
            ui.label(&detail, centred(dw), iy(34.0), small, false, color::TEXT_DIM);
        } else if !panel.members.is_empty() {
            ui.label(tr("Nearby players"), ib[0] + 6.0 * s, iy(3.0), lay.font(11.0), true, color::TEXT_MUTED);
            let classes = crate::stars::class_count(ui.data);
            for (id, name, level, tint) in &panel.members {
                let br = panel.buttons.iter().find(|(b, _)| *b == Button::Member(*id)).map(|(_, r)| *r).unwrap_or([0.0; 4]);
                if inside(br, mouse) {
                    theme::fill(ui.renderer, br, 3.0 * s, 0xFFFFFF, 0.07);
                }
                let p = world.objects.get(id);
                let size = lay.font(11.5);
                // Everything centred on the row's middle: the name's capitals, the star and the
                // character.
                let cy = br[1] + br[3] / 2.0;
                let y = cy - size * 0.42;
                // Their rank star, as in chat and their card, then their character.
                let mut x = br[0] + 3.0 * s;
                if let Some(stars) = p.and_then(|p| p.stat_int(30)).filter(|&n| n >= 0) {
                    let k = size / 15.0;
                    let hard = crate::stars::HardLook::from_stat(p.and_then(|p| p.stat_int(bsk_proto::stat::HARD_MODE)).unwrap_or(0), classes);
                    crate::stars::icon_hard(ui.renderer, x + 8.0 * k, cy, k, crate::stars::color(stars, classes), hard);
                    x += 17.0 * k;
                }
                let class = p.and_then(|p| ui.data.objects.get(&p.object_type)).map(|d| d.display_id.clone());
                if let Some(p) = p {
                    draw_mini_portrait(ui, p, x + 8.0 * s, cy, s);
                    x += 20.0 * s;
                }
                ui.label(name, x, y, size, true, *tint);
                let lv = format!("{level}");
                let lw = ui.measure(&lv, size, false);
                let lx = br[0] + br[2] - lw - 4.0 * s;
                ui.label(&lv, lx, y, size, false, color::TEXT_MUTED);
                // The class beside the level, where it fits.
                if let Some(class) = class {
                    let small = lay.font(10.0);
                    let cw = ui.measure(&class, small, false);
                    if x + ui.measure(name, size, true) + 6.0 * s < lx - cw - 5.0 * s {
                        ui.label(&class, lx - cw - 5.0 * s, cy - small * 0.42, small, false, color::TEXT_DIM);
                    }
                }
            }
        }
    }

    // The interact area's title: what we stand by (a bag's slots fill the box, so not a bag's).
    if let Some(target) = panel.interact.as_ref().filter(|t| t.kind != InteractKind::Container) {
        let size = lay.font(13.0);
        let w = ui.measure(&target.name, size, true);
        ui.label(&target.name, centred(w), iy(6.0), size, true, color::ACCENT_HI);
        // An NPC: what it does (or who we are to it).
        if let InteractKind::Npc { kind, rank_req, price } = target.kind {
            let (line, _) = crate::npc::interact_text(kind, me, rank_req, price);
            let small = lay.font(11.5);
            let lw = ui.measure(&line, small, false);
            ui.label(&line, centred(lw), iy(26.0), small, false, color::TEXT_DIM);
        }
        // A shop: what it sells, and the rank it asks for.
        if let InteractKind::Shop { rank_req, .. } = target.kind {
            if let Some((r, item)) = panel.shop_icon {
                ui.slot_box(r, if item > 0 { crate::screens::tier_edge(ui.data, item) } else { None }, inside(r, mouse), s);
                let shop_type = world.objects.get(&target.id).map(|o| o.object_type as i32).unwrap_or(-1);
                ui.item_icon(if item > 0 { item } else { shop_type }, 80, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, s);
            }
            if rank_req > 0 {
                let t = tf!("Rank {rank_req} needed", rank_req);
                let small = lay.font(10.0);
                let tw = ui.measure(&t, small, true);
                ui.label(&t, centred(tw), iy(32.0), small, true, 0xFFB070);
            }
        }
    }

    // Buttons: Nexus, and Enter for a portal.
    for (button, r) in &panel.buttons {
        let (label, kind) = match button {
            Button::Nexus => {
                // The Nexus's picture (its keep), then the key.
                let hover = inside(*r, mouse);
                ui.button(*r, "", Kind::Secondary, hover, s);
                if state.nexus_key.is_empty() {
                    ui_icon(ui, ui_icon::NEXUS, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, 24.0 * s);
                    continue;
                }
                // Sized as the gold and fame are: a 16-unit picture, the key at 16, each centred
                // on the button's middle (the key by the middle of its letters).
                let size = lay.font(16.0);
                let kw = ui.measure(&state.nexus_key, size, true);
                let (icon_w, gap) = (16.0 * s, 6.0 * s);
                let x0 = (r[0] + (r[2] - icon_w - gap - kw) / 2.0).round();
                let cy = r[1] + r[3] / 2.0;
                ui_icon(ui, ui_icon::NEXUS, x0 + icon_w / 2.0, cy, icon_w + 4.0 * s);
                let mid = ui.digit_middle(size, true);
                ui.label(&state.nexus_key, x0 + icon_w + gap, (cy - mid).round(), size, true, color::TEXT);
                continue;
            }
            Button::Quests => {
                // Ember while rewards wait, with their count on a gold badge at the corner.
                let hover = inside(*r, mouse);
                let ready = state.quests_ready;
                ui.button(*r, "", if ready > 0 { Kind::Primary } else { Kind::Secondary }, hover, s);
                // the quest log's scroll (its key is in the tooltip)
                ui_icon(ui, ui_icon::QUEST, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, 22.0 * s);
                if ready > 0 {
                    let d = 17.0 * s;
                    let br = [r[0] + r[2] - d * 0.7, r[1] - d * 0.35, d, d];
                    theme::fill(ui.renderer, [br[0] - s, br[1] - s, d + 2.0 * s, d + 2.0 * s], d / 2.0 + s, 0x000000, 0.5);
                    theme::fill(ui.renderer, br, d / 2.0, color::GOLD, 1.0);
                    let t = if ready > 9 { "9+".to_owned() } else { ready.to_string() };
                    let ts = lay.font(11.0);
                    let tw = ui.measure(&t, ts, true);
                    ui.label(&t, br[0] + (d - tw) / 2.0, (br[1] + d / 2.0 - ui.digit_middle(ts, true)).round(), ts, true, color::ACCENT_TEXT);
                }
                continue;
            }
            Button::Pass => {
                // The tier in a ring filling towards the next, gold once Gilded; a badge counts
                // what waits.
                let Some(p) = state.pass else { continue };
                let hover = inside(*r, mouse);
                ui.button(*r, "", if p.ready > 0 { Kind::Primary } else { Kind::Secondary }, hover, s);
                crate::pass::hud_crest(ui, *r, &p, s);
                if p.ready > 0 {
                    let d = 17.0 * s;
                    let br = [r[0] + r[2] - d * 0.7, r[1] - d * 0.35, d, d];
                    theme::fill(ui.renderer, [br[0] - s, br[1] - s, d + 2.0 * s, d + 2.0 * s], d / 2.0 + s, 0x000000, 0.5);
                    theme::fill(ui.renderer, br, d / 2.0, color::GOLD, 1.0);
                    let t = if p.ready > 9 { "9+".to_owned() } else { p.ready.to_string() };
                    let ts = lay.font(11.0);
                    let tw = ui.measure(&t, ts, true);
                    ui.label(&t, br[0] + (d - tw) / 2.0, (br[1] + d / 2.0 - ui.digit_middle(ts, true)).round(), ts, true, color::ACCENT_TEXT);
                }
                continue;
            }
            Button::Vault => {
                // The vault chest's picture.
                ui.button(*r, "", Kind::Secondary, inside(*r, mouse), s);
                object_icon(ui, crate::vault::VAULT_CHEST, r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, 20.0 * s);
                continue;
            }
            Button::Enter(_) => {
                ui.button_key(*r, tr("Enter"), &state.interact_key, Kind::Primary, inside(*r, mouse), s);
                continue;
            }
            Button::Buy(_) => match panel.interact.as_ref().map(|i| i.kind) {
                Some(InteractKind::Shop { price, currency, .. }) => (tf!("Buy  ·  {price}", price = price_text(price, currency)), Kind::Primary),
                _ => continue,
            },
            Button::BuyGold(_) => match panel.interact.as_ref().map(|i| i.kind) {
                Some(InteractKind::Shop { gold_price, .. }) => (tf!("Buy  ·  {price}", price = price_text(gold_price, 0)), Kind::Primary),
                _ => continue,
            },
            Button::Npc(_) => match panel.interact.as_ref().map(|i| i.kind) {
                // with the interact key after it, as Enter has
                Some(InteractKind::Npc { kind, rank_req, price }) => match crate::npc::interact_text(kind, me, rank_req, price).1 {
                    Some((text, k)) => {
                        ui.button_key(*r, &text, &state.interact_key, k, inside(*r, mouse), s);
                        continue;
                    }
                    None => continue,
                },
                _ => continue,
            },
            Button::InviteYes => (if matches!(social.invite, Some(crate::game::Invite::Trade { .. })) { tr("Trade") } else { tr("Join") }.to_owned(), Kind::Primary),
            Button::InviteNo => (tr("Decline").to_owned(), Kind::Secondary),
            Button::GuideOff => {
                ui.button(*r, tr("I know my way"), Kind::Secondary, inside(*r, mouse), s * 0.85);
                continue;
            }
            _ => continue,
        };
        ui.button(*r, &label, kind, inside(*r, mouse), s);
    }
}

/// The most slots a side of the trade shows: equipment, inventory and backpack.
const TRADE_SLOTS: usize = 20;

/// Where slot `i` of a side of the trade window sits, that side's left edge at `x0`: four
/// across (equipment, then the inventory), the backpack's rows set a little apart below.
fn trade_slot_rect(r: [f32; 4], x0: f32, i: usize, s: f32) -> [f32; 4] {
    let row = i / 4;
    let gap = if row >= 3 { 8.0 } else { 0.0 };
    [x0 + (i % 4) as f32 * 46.0 * s, r[1] + (70.0 + row as f32 * 46.0 + gap) * s, 42.0 * s, 42.0 * s]
}

/// Where the trade window's slots end (unscaled, from its top): three rows, five with a backpack
/// on either side.
fn trade_slots_bottom(trade: &crate::game::Trade) -> f32 {
    let slots = trade.mine.len().max(trade.theirs.len()).clamp(12, TRADE_SLOTS);
    let rows = slots.div_ceil(4);
    70.0 + rows as f32 * 46.0 + if rows > 3 { 8.0 } else { 0.0 }
}

/// The trade window (`TradePanel`) and the player menu (`PlayerMenu`), over the view.
pub fn draw_windows(ui: &mut Ui, lay: &Layout, world: &World, panel: &Panel, social: &Social, mouse: (f64, f64)) {
    let s = lay.s;
    if let (Some(r), Some(trade)) = (panel.trade_rect, social.trade) {
        theme::panel(ui.renderer, r, s);
        let title = tf!("Trading with {name}", name = trade.partner);
        ui.label(&title, r[0] + 20.0 * s, r[1] + 16.0 * s, lay.font(18.0), true, color::TEXT);
        let (my_room, their_room) = trade.space_ok();
        let mut hovered = None;
        for (items, offer, x0, mine) in [(&trade.mine, &trade.my_offer, r[0] + 20.0 * s, true), (&trade.theirs, &trade.their_offer, r[0] + 230.0 * s, false)] {
            let (label, note, note_c) = if mine {
                let (n, c) = if !my_room {
                    (tr("Not enough space!"), color::DANGER)
                } else if trade.i_accepted {
                    (tr("Trade accepted!"), color::GOOD)
                } else {
                    (tr("Click the items to offer"), color::TEXT_DIM)
                };
                (tr("Your offer"), n, c)
            } else {
                let (n, c) = if !their_room {
                    (tr("Not enough space!"), color::DANGER)
                } else if trade.they_accepted {
                    (tr("Trade accepted!"), color::GOOD)
                } else {
                    (tr("Choosing items…"), color::TEXT_DIM)
                };
                (tr("Their offer"), n, c)
            };
            ui.label(label, x0, r[1] + 48.0 * s, lay.font(13.0), true, color::TEXT_DIM);
            for (i, item) in items.iter().take(TRADE_SLOTS).enumerate() {
                let sr = trade_slot_rect(r, x0, i, s);
                let on = offer.get(i).copied().unwrap_or(false);
                let over = inside(sr, mouse);
                let clickable = mine && item.tradeable && item.item > 0;
                let edge = if on { Some(color::GOOD) } else if item.item > 0 { crate::screens::tier_edge(ui.data, item.item) } else { None };
                ui.slot_box(sr, edge, over && clickable, s);
                if on {
                    theme::fill(ui.renderer, [sr[0] + s, sr[1] + s, sr[2] - 2.0 * s, sr[3] - 2.0 * s], 4.0 * s, color::GOOD, 0.18);
                }
                if item.item > 0 {
                    let dim = !item.tradeable;
                    ui.item_icon(item.item, 80, sr[0] + sr[2] / 2.0, sr[1] + sr[3] / 2.0, s);
                    draw_data_marks(ui, &item.item_data, sr, s);
                    if dim {
                        theme::fill(ui.renderer, sr, 5.0 * s, 0x000000, 0.5);
                    }
                    if over {
                        hovered = Some((item.item, item.item_data.as_str()));
                    }
                }
            }
            ui.label(note, x0, r[1] + (trade_slots_bottom(trade) + 4.0) * s, lay.font(12.0), true, note_c);
        }
        // Accept waits a moment after any change, then needs room on both sides.
        let wait = (crate::game::TRADE_ACCEPT_DELAY - (social.now - trade.changed_at)).max(0);
        for (b, br) in &panel.buttons {
            match b {
                Button::TradeCancel => ui.button(*br, tr("Cancel"), Kind::Secondary, inside(*br, mouse), s),
                Button::TradeAccept => {
                    let ready = wait == 0 && my_room && their_room && !trade.i_accepted;
                    let label = if trade.i_accepted { tr("Accepted").to_owned() } else if wait > 0 { tf!("Accept ({n})", n = (wait + 999) / 1000) } else { tr("Accept").to_owned() };
                    ui.button(*br, &label, if ready { Kind::Primary } else { Kind::Secondary }, ready && inside(*br, mouse), s);
                }
                _ => {}
            }
        }
        if let Some((item, item_data)) = hovered {
            let lines = item_tooltip_with(ui.data, item, world.player(), SlotKind::Shop, &ItemState::of(item_data, world.player()));
            draw_tooltip(ui, lay, &lines, Some(item), crate::screens::tier_edge(ui.data, item), mouse);
        }
    }
    if let Some(r) = panel.menu_rect {
        theme::shadow(ui.renderer, r, 8.0 * s, 10.0 * s, 0.5);
        theme::frame(ui.renderer, r, 8.0 * s, s.max(1.0), (color::BORDER_HI, 1.0), ((color::PANEL_TOP, 0.98), (color::PANEL_BOTTOM, 0.98)));
        let name = panel
            .buttons
            .iter()
            .find_map(|(b, _)| if let Button::Menu(_, id) = b { Some(*id) } else { None })
            .and_then(|id| world.objects.get(&id))
            .and_then(|o| {
                let npc = ui.data.objects.get(&o.object_type).filter(|d| !d.player);
                npc.map(|d| d.display_id.as_str()).or(o.name())
            })
            .unwrap_or("")
            .to_owned();
        ui.label(&name, r[0] + 10.0 * s, r[1] + 7.0 * s, lay.font(14.0), true, color::ACCENT_HI);
        for (b, br) in &panel.buttons {
            let Button::Menu(opt, _) = b else { continue };
            let over = inside(*br, mouse);
            if over {
                theme::fill(ui.renderer, *br, 4.0 * s, color::ACCENT, 0.22);
            }
            let size = lay.font(13.0);
            let (c, bold) = match opt {
                MenuOpt::Ignore => (0xFF8A80, false),
                MenuOpt::ConfirmIgnore => (color::DANGER, true),
                _ => (color::TEXT, false),
            };
            if matches!(opt, MenuOpt::ConfirmIgnore) && !over {
                theme::fill(ui.renderer, *br, 4.0 * s, color::DANGER, 0.14);
            }
            ui.label_fit(opt.label(), br[0] + 8.0 * s, br[1] + (br[3] - size * 1.22) / 2.0, br[2] - 12.0 * s, size, bold, c);
        }
    }
}

impl HudState {
    /// Open the player menu for `id` at `pos` (a name clicked in the chat).
    pub fn open_menu(&mut self, id: i32, pos: (f64, f64)) {
        self.menu = Some((id, (pos.0 as f32, pos.1 as f32)));
        self.ignore_asked = None;
    }
}

/// Where the visit request goes: the world's top right corner, under the gold and fame.
pub struct VisitLayout {
    pub frame: [f32; 4],
    pub yes: [f32; 4],
    pub no: [f32; 4],
}

pub fn visit_layout(lay: &Layout) -> VisitLayout {
    let s = lay.s;
    let (w, h, pad) = (220.0, 84.0, 8.0);
    let right = lay.credits_right() - 8.0 * s;
    let frame = [(right - w * s).round(), (lay.minimap_box()[1] + 118.0 * s).round(), w * s, h * s];
    let bw = (w - 3.0 * pad) / 2.0;
    let yes = within(frame, s, pad, h - pad - 28.0, bw, 28.0);
    let no = within(frame, s, 2.0 * pad + bw, h - pad - 28.0, bw, 28.0);
    VisitLayout { frame, yes, no }
}

/// Someone's /visit or /summon (`VisitRequest`): who wants to join us (or us to join them), where,
/// a bar running down to the time out, and Yes and No. Only the mouse answers it, so play goes on
/// around it.
pub fn draw_visit(ui: &mut Ui, lay: &Layout, v: &crate::game::VisitAsk, now: i32, mouse: (f64, f64)) {
    let s = lay.s;
    let vl = visit_layout(lay);
    let f = vl.frame;
    hud_box(ui, f, s);
    let x0 = f[0] + 10.0 * s;
    let size = lay.font(13.0);
    // the name stands out wherever the language puts it in the line
    let line = if v.summon { tr("{name} wants to summon you") } else { tr("{name} wants to visit you") };
    let (before, after) = line.split_once("{name}").unwrap_or(("", line));
    let bw = ui.measure(before, size, false);
    let name_w = ui.measure(&v.name, size, true);
    ui.label(before, x0, f[1] + 8.0 * s, size, false, color::TEXT);
    ui.label(&v.name, x0 + bw, f[1] + 8.0 * s, size, true, color::ACCENT_HI);
    ui.label(after, x0 + bw + name_w, f[1] + 8.0 * s, size, false, color::TEXT);
    let left_ms = (v.until - now).max(0);
    let small = lay.font(11.0);
    let secs = (left_ms + 999) / 1000;
    let detail = match (v.world.is_empty(), v.summon) {
        (true, _) => tf!("{secs} s to answer", secs),
        (false, true) => tf!("to their {world}  ·  {secs} s", world = v.world, secs),
        (false, false) => tf!("in your {world}  ·  {secs} s", world = v.world, secs),
    };
    ui.label(&detail, x0, f[1] + 27.0 * s, small, false, color::TEXT_DIM);
    // the time left, as a thin bar over the buttons
    let full = f[2] - 20.0 * s;
    let share = (left_ms as f32 / v.total.max(1) as f32).min(1.0);
    theme::fill(ui.renderer, [x0, f[1] + 43.0 * s, full, 3.0 * s], 1.5 * s, 0xFFFFFF, 0.10);
    theme::fill(ui.renderer, [x0, f[1] + 43.0 * s, (full * share).max(0.0), 3.0 * s], 1.5 * s, color::ACCENT, 0.9);
    ui.button(vl.yes, tr("Yes"), Kind::Primary, inside(vl.yes, mouse), s);
    ui.button(vl.no, tr("No"), Kind::Secondary, inside(vl.no, mouse), s);
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_company_dot_opens_its_menu() {
        let lay = Layout::new(1920, 1080);
        let panel = Panel {
            slots: Vec::new(),
            buttons: Vec::new(),
            interact: None,
            has_backpack: false,
            shop_icon: None,
            trade_rect: None,
            menu_rect: None,
            pinned: None,
            members: Vec::new(),
            minimap_players: vec![(3, "Bob".into(), (300.0, 100.0))],
            minimap_company: vec![(8, "Pip".into(), (104.0, 100.0)), (9, "Tilly".into(), (101.0, 100.0)), (10, "Bram".into(), (301.0, 100.0))],
            minimap: None,
            history: Vec::new(),
        };
        let menu = |x: f64| {
            let (mut state, mut actions) = (HudState::default(), Vec::new());
            panel.press(&mut state, &lay, (x, 100.0), false, 0, &mut actions);
            state.menu.map(|m| m.0)
        };
        // the nearest of them; a player there comes first
        assert_eq!((menu(100.0), menu(301.0), menu(200.0)), (Some(9), Some(3), None));
    }

    #[test]
    fn ignore_asks_for_a_second_click() {
        let lay = Layout::new(1920, 1080);
        let menu = |opt: MenuOpt| Panel {
            slots: Vec::new(),
            buttons: vec![(Button::Menu(opt, 7), [100.0, 100.0, 140.0, 26.0])],
            interact: None,
            has_backpack: false,
            shop_icon: None,
            trade_rect: None,
            menu_rect: Some([94.0, 70.0, 160.0, 64.0]),
            pinned: None,
            members: Vec::new(),
            minimap_players: Vec::new(),
            minimap_company: Vec::new(),
            minimap: None,
            history: Vec::new(),
        };
        let mut state = HudState { menu: Some((7, (94.0, 70.0))), ..Default::default() };
        let mut actions = Vec::new();
        // The first click only asks: the menu stays open and nothing is sent.
        assert!(menu(MenuOpt::Ignore).press(&mut state, &lay, (110.0, 110.0), false, 0, &mut actions));
        assert!(actions.is_empty());
        assert_eq!(state.ignore_asked, Some(7));
        assert!(state.menu.is_some());
        // The second, on the option now asking to confirm, ignores them and closes the menu.
        menu(MenuOpt::ConfirmIgnore).press(&mut state, &lay, (110.0, 110.0), false, 0, &mut actions);
        assert!(matches!(actions.as_slice(), [Action::Button(Button::Menu(MenuOpt::Ignore, 7))]));
        assert_eq!((state.menu, state.ignore_asked), (None, None));
        // A click elsewhere after asking forgets the question.
        let mut state = HudState { menu: Some((7, (94.0, 70.0))), ignore_asked: Some(7), ..Default::default() };
        let mut actions = Vec::new();
        menu(MenuOpt::ConfirmIgnore).press(&mut state, &lay, (600.0, 600.0), false, 0, &mut actions);
        assert!(actions.is_empty());
        assert_eq!((state.menu, state.ignore_asked), (None, None));
    }

    #[test]
    fn portal_button_waits_for_its_panel() {
        let (locked, fame) = (Default::default(), HashMap::new());
        let social = Social { trade: None, invite: None, locked: &locked, ignored: &locked, now: 0, history: &[], fame: &fame, pet: None, arena_votes: None, arena_next: None, visit: None, crucible_ask: None , death_fame: None};
        let (lay, data, world) = (Layout::new(1920, 1080), GameData::default(), World::new(10, 10, "test", 1));
        let mut state = HudState::default();
        let mut panel = Panel::new(&lay, &world, &data, &state, &social);
        // The portal under an emptied bag shows in its place, its button where the bag's slots were.
        panel.interact = Some(Interact { id: 7, name: "Portal".into(), kind: InteractKind::Portal });
        let r = [10.0, 10.0, 50.0, 20.0];
        panel.buttons.push((Button::Enter(7), r));
        let at = (20.0, 20.0);
        let press = |state: &mut HudState, now: i32| {
            let mut actions = Vec::new();
            assert!(panel.press(state, &lay, at, false, now, &mut actions));
            actions.iter().any(|a| matches!(a, Action::Button(Button::Enter(7))))
        };
        state.see_interact(Some(3), 0); // the bag
        state.see_interact(Some(7), 1000);
        assert!(!press(&mut state, 1000), "a click on the bag pressed the portal's button");
        assert!(!press(&mut state, 1200));
        state.see_interact(Some(7), 1600);
        assert!(press(&mut state, 1600), "the portal's button doesn't work");
        // The bag shown again, and then the portal: it waits again.
        state.see_interact(Some(3), 1700);
        state.see_interact(Some(7), 1800);
        assert!(!press(&mut state, 1900));
    }
}
