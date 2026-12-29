//! The HUD (`HUDView`) and chat (`TextBox`), laid out for whatever size the window is.
//!
//! The AIR client's HUD is a 200×600 panel beside a 600×600 view. Here the world fills the
//! whole window and the HUD is one bar down its right, scaled by one factor (`Layout::s`)
//! chosen from the window's width and height: the minimap square in the top corner, the
//! experience, HP and MP bars, a menu button that opens the character card (portrait, name, and
//! the stats or the fame records); and from the bottom, the interact area (bags, portals,
//! invitations, the players nearby), the inventory, the tabs and potions, the equipment and the
//! Nexus button. Gold and fame sit beside it, the boss (or the boss history) at the top left.
//!
//! Everything is worked out each frame from the current size, so resizing or going fullscreen
//! just works.
//!
//! Items move the AIR client's way (`ItemGridMediator`): drag between slots to swap, onto the
//! world to drop, double-click to equip or use (or take from a bag), shift-click to use.

use crate::i18n::{tf, tn, tr};
use crate::redraw::{Dye, Redrawer};
use crate::sprites::{SrcRect, Sprites};
use crate::theme::{self, color, Kind};
use crate::text::{Fonts, Style, Text};
use bsk_data::{GameData, ObjectClass, ObjectDesc, TextureData, TextureRef};
use bsk_render::{Quad, Renderer, Tint};
use bsk_world::{GameObj, World};
use std::collections::HashMap;

pub use crate::itemtip::{item_tooltip, item_tooltip_imprinted, item_tooltip_pet, item_tooltip_with, ItemState};
use crate::itemtip::{DOWN, UP};

mod arena;
mod boss;
mod card;
mod chat;
mod layout;
mod marks;
mod minimap;
mod panel;
mod players;
mod slots;
mod tooltip;
mod ui;

pub use arena::*;
pub use boss::*;
pub use card::*;
pub use chat::*;
pub use layout::*;
pub use marks::*;
pub use minimap::*;
pub use panel::*;
pub use players::*;
pub use slots::*;
pub use tooltip::*;
pub use ui::*;

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_tooltips_rule_goes_under_its_icon() {
        let text = || Line::new("Jade Golem", 18.0, true, VALUE);
        assert_eq!(lines_beside_icon(&[text(), text(), Line::rule()]), 2);
        // a pet has no tag under its name
        assert_eq!(lines_beside_icon(&[text(), Line::rule(), text()]), 1);
    }

    #[test]
    fn a_window_on_a_phone_reads_and_scrolls() {
        // the menus' sheet: a phone's, the same with its keyboard open; a tablet's likewise
        assert_eq!(page::sheet_height(780.0, 780.0, 2.0), 1080.0);
        assert_eq!(page::sheet_height(360.0, 780.0, 2.0), 1080.0);
        assert_eq!(page::sheet_height(800.0, 1600.0, 2.0), 1600.0);
        assert_eq!(page::sheet_height(600.0, 600.0, 2.0), 960.0);
        // fitted as ever without a reading size
        page::begin(0.0);
        let (s, r) = page::fit(1688.0, 780.0, 960.0, 640.0, 1.0);
        assert_eq!((s, r[1]), (1.0, 70.0));
        // a phone: drawn at the reading size, from near the top, and it scrolls
        page::begin(1.6);
        let (s, r) = page::fit(1688.0, 780.0, 960.0, 640.0, 1.1);
        assert_eq!(s, 1.6);
        assert_eq!(r[1], 16.0);
        page::begin(1.6);
        assert!((page::room() - (1024.0 + 32.0 - 780.0)).abs() < 0.01);
        assert_eq!(page::scroll(-100.0), -100.0, "a finger up scrolls the window down");
        let (_, r) = page::fit(1688.0, 780.0, 960.0, 640.0, 1.1);
        assert_eq!(r[1], -84.0);
        // past the end, the rest is the list's
        assert!(page::scroll(-1000.0) > -200.0);
        // no wider than the screen
        let (s, _) = page::fit(900.0, 780.0, 960.0, 640.0, 0.5);
        assert!(s * 960.0 <= 900.0);
        // the window closed: back to the top
        page::begin(1.6);
        page::begin(1.6);
        assert_eq!((page::pan(), page::room()), (0.0, 0.0));
        page::begin(0.0);
    }

    #[test]
    fn glass_lines_are_marked_and_local() {
        let line = |recipient: &str| ChatLine { name: "Seer".into(), recipient: recipient.into(), text: "nice dodge".into(), name_color: 0, text_color: 0, stars: 3, title: 0, hard: 0, at: 0, reply: false };
        let pieces = line("*Glass*").pieces("Me");
        assert_eq!(pieces[0].0, "[Scrying Glass] ");
        assert_eq!(pieces[1].0, "<Seer> ");
        assert_eq!(pieces[2], ("nice dodge".to_owned(), GLASS_COLOUR, false));
        assert_eq!(channel_of(&line("*Glass*")), ChatChannel::Local);
        assert_eq!(channel_of(&line("*All*")), ChatChannel::All);
        assert_eq!(channel_of(&line("*Guild*")), ChatChannel::Guild);
        assert_eq!(channel_of(&line("*Party*")), ChatChannel::Party);
        assert_eq!(channel_of(&line("")), ChatChannel::Local);
    }

    #[test]
    fn chat_kinds_and_what_shows() {
        let line = |name: &str, recipient: &str| ChatLine { name: name.into(), recipient: recipient.into(), text: "hi".into(), name_color: 0, text_color: 0, stars: -1, title: 0, hard: 0, at: 0, reply: false };
        // the game's own: the server's notices, help, errors, NPCs and bosses, the Support Bot
        for name in ["", "&", "*Client*", "*Help*", "*Error*", "#The Warden of the Seal", "#Support Bot", "@Event"] {
            assert_eq!(kind_of(&line(name, "")), ChatKind::System, "{name}");
        }
        // players and the Scrying Glass are Local, whispers (either way) their own, the channels
        // theirs
        assert_eq!(kind_of(&line("Bob", "")), ChatKind::Local);
        assert_eq!(kind_of(&line("Bob", "Me")), ChatKind::Whispers);
        assert_eq!(kind_of(&line("Me", "Bob")), ChatKind::Whispers);
        assert_eq!(kind_of(&line("Bob", "*Glass*")), ChatKind::Local);
        assert_eq!(kind_of(&line("Bob", "*All*")), ChatKind::All);
        assert_eq!(kind_of(&line("Bob", "*Guild*")), ChatKind::Guild);
        assert_eq!(kind_of(&line("", "*Party*")), ChatKind::Party);
        // the bits are apart and make up EVERY
        assert_eq!(ChatKind::ALL.iter().fold(0, |m, k| m | k.bit()), ChatKind::EVERY);
        let no_system = ChatKind::System.bit();
        assert!(chat_shows(&line("#Oryx", ""), 0));
        assert!(!chat_shows(&line("#Oryx", ""), no_system));
        assert!(chat_shows(&line("Bob", ""), no_system));
        assert!(!chat_shows(&line("Bob", "*Guild*"), ChatKind::Guild.bit()));
        assert!(!chat_shows(&line("Bob", "Me"), ChatKind::Whispers.bit()));
        assert!(chat_shows(&line("Bob", "Me"), ChatKind::Local.bit()));
        // an answer to our own command shows whatever is hidden
        assert!(chat_shows(&ChatLine { reply: true, ..line("", "") }, no_system));
    }

    #[test]
    fn tooltip_credits_a_players_sprite() {
        let mut data = GameData::default();
        data.add_objects(
            r#"<Objects>
                <Object type="0x7001" id="Drawn Potion"><Class>Equipment</Class><Item/><SlotType>10</SlotType>
                    <Texture><File>communitySprites8x8</File><Index>0x0</Index></Texture><SpriteBy>Painter</SpriteBy>
                    <Description>Tasty.</Description><Consumable/></Object>
                <Object type="0x7002" id="Plain Potion"><Class>Equipment</Class><Item/><SlotType>10</SlotType><Consumable/></Object>
            </Objects>"#,
        )
        .unwrap();
        let text = |item: i32| -> Vec<String> {
            item_tooltip(&data, item, None, SlotKind::Shop).iter().map(|l| l.pieces.iter().map(|p| p.0.as_str()).collect()).collect()
        };
        assert_eq!(text(0x7001).last().map(String::as_str), Some("Sprite by Painter"));
        assert!(!text(0x7002).iter().any(|l| l.starts_with("Sprite by")));
    }

    #[test]
    fn apotheosis_of_balance_shows_what_it_changes() {
        use bsk_data::imprint::{with_choice, APOTHEOSIS_OF_BALANCE};
        let mut data = GameData::default();
        data.add_objects(
            r#"<Objects>
                <Object type="0x20" id="Hero"><Class>Player</Class><Player/></Object>
                <Object type="0x7101" id="Worn Ring"><Class>Equipment</Class><Item/><SlotType>9</SlotType><Ascended/>
                    <ActivateOnEquip stat="0" amount="200">IncrementStat</ActivateOnEquip>
                    <ActivateOnEquip stat="26" amount="10">IncrementStat</ActivateOnEquip>
                    <ActivateOnEquip stat="27" amount="10">IncrementStat</ActivateOnEquip></Object>
                <Object type="0x7102" id="Other Ring"><Class>Equipment</Class><Item/><SlotType>9</SlotType><Ascended/>
                    <ActivateOnEquip stat="0" amount="100">IncrementStat</ActivateOnEquip></Object>
            </Objects>"#,
        )
        .unwrap();
        // HP raised, Vitality and Wisdom lowered, on the worn ring: the server's boosts are then
        // HP 200 + 20, Vitality (40 + 10) less 10, Wisdom (50 + 10) less 12
        let balance = with_choice(APOTHEOSIS_OF_BALANCE, 0, [6, 7]);
        let int = |id: u8, v: i32| bsk_proto::StatData { id, value: bsk_proto::StatValue::Int(v) };
        let stats = vec![
            int(stat::MAX_HP, 920),
            int(stat::MAX_HP_BOOST, 220),
            int(stat::VITALITY, 40),
            int(stat::VITALITY_BOOST, 0),
            int(stat::WISDOM, 48),
            int(stat::WISDOM_BOOST, -2),
            int(slot_stat(3), 0x7101),
            bsk_proto::StatData { id: slot_data_stat(3), value: bsk_proto::StatValue::Str(format!(r#"{{"Imprints":[0,0,0,{balance}]}}"#)) },
        ];
        let hero = bsk_proto::ObjectData {
            object_type: 0x20,
            status: bsk_proto::ObjectStatus { object_id: 1, pos: bsk_proto::WorldPos { x: 1.5, y: 1.5 }, stats: stats.into() },
        };
        let mut world = World::new(4, 4, "test", 1);
        world.apply_update(&bsk_proto::Update { new_objs: vec![hero].into(), ..Default::default() }, &data, 0);
        world.me = Some(1);
        let me = world.player().unwrap();
        assert_eq!(slot_imprints(me, 3)[3], balance);
        assert_eq!(apotheosis_change(&data, me, 0x7101, balance), Some([20, 0, 0, 0, 0, 0, -10, -12]));
        // another ring in its place: what it adds counts instead of the worn one's
        assert_eq!(apotheosis_change(&data, me, 0x7102, balance), Some([10, 0, 0, 0, 0, 0, -8, -10]));
        // and in the tooltip
        let text: Vec<String> = imprint_lines(&data, 0x7101, [0, 0, 0, balance], Some(me)).iter().map(|l| l.pieces.iter().map(|p| p.0.as_str()).collect()).collect();
        for want in ["+20 Maximum HP", "-10 Vitality", "-12 Wisdom"] {
            assert!(text.iter().any(|l| l == want), "{want} in {text:?}");
        }
    }

    #[test]
    fn layout_fits_any_window() {
        for (w, h) in [(800, 600), (1920, 1080), (3840, 2160), (640, 1200), (1200, 400), (320, 240)] {
            let l = Layout::new(w, h);
            let small = l.s == 0.45;
            assert!(HUD_H * l.s <= h as f32 + 0.5 || small, "{w}×{h}: HUD too tall");
            // The card fills the space down to the Nexus button, and has room for its page.
            let card = l.card_box();
            assert!(card[1] + card[3] <= l.nexus_button()[1] + 0.5 || small, "{w}×{h}: the card runs into the Nexus button");
            assert!(l.card_body()[3] >= 60.0 * l.s - 0.5, "{w}×{h}: the card's page is too short");
            assert!(l.column()[0] >= 0.0, "{w}×{h}: the bar is off the window");
            assert!(l.credits_right() > 0.0);
            assert_eq!(l.view_w(), w as f32);
        }
    }

    /// Every button of the Nexus button's row is big enough to press and clear of the next, in
    /// the vault and during a Realm Pass season too.
    #[test]
    fn the_nexus_row_shares_its_space() {
        let l = Layout::new(1920, 1080);
        for (vault, pass) in [(false, false), (false, true), (true, false), (true, true)] {
            let mut row = vec![l.nexus_button(), l.quests_button(vault, pass)];
            row.extend(pass.then(|| l.pass_button(vault)));
            row.extend(vault.then(|| l.vault_button()));
            assert!(row.iter().all(|r| r[2] >= 36.0 * l.s), "vault {vault}, pass {pass}: {row:?}");
            assert!(row.windows(2).all(|w| w[0][0] + w[0][2] < w[1][0] + 0.5), "vault {vault}, pass {pass}: {row:?}");
        }
    }

    #[test]
    fn grids_line_up() {
        let l = Layout::new(1920, 1080);
        // The equipment and the inventory line up slot for slot, inside the bar.
        for i in 0..4 {
            let (e, v) = (grid_slot(l.equip_box(), l.s, 4, i), grid_slot(l.inventory_box(), l.s, 4, i));
            assert_eq!(e[0], v[0]);
            assert!(v[1] > e[1]);
        }
        // The last inventory slot sits inside its box, and the box inside the bar.
        let (inv, last) = (l.inventory_box(), grid_slot(l.inventory_box(), l.s, 4, 7));
        assert!(last[0] + last[2] <= inv[0] + inv[2] + 0.5 && last[1] + last[3] <= inv[1] + inv[3] + 0.5);
        assert!(inv[0] + inv[2] <= l.w + 0.5);
        assert!(l.on_panel(inv[0] as f64 + 1.0, inv[1] as f64 + 1.0));
        assert!(!l.on_panel(l.w as f64 / 2.0, l.h as f64 / 2.0));
    }

    #[test]
    fn chat_colours() {
        let line = |name: &str, recipient: &str| ChatLine {
            name: name.into(),
            recipient: recipient.into(),
            text: "hi".into(),
            name_color: 0,
            text_color: 0,
            stars: -1,
            title: 0,
            hard: 0,
            at: 0,
            reply: false,
        };
        assert_eq!(line("Bob", "").pieces("Me"), vec![("<Bob> ".into(), 0x00FF00, false), ("hi".into(), 0xFFFFFF, false)]);
        assert_eq!(line("", "").pieces("Me"), vec![("hi".into(), 0xFFFF00, false)]);
        assert_eq!(line("#Oryx", "").pieces("Me")[0], ("<Oryx> ".into(), 0xFFA800, false));
        // A tell we sent shows who it went to.
        assert_eq!(line("Me", "Bob").pieces("Me")[0], ("To: ".into(), 0x00F0FF, false));
        // a Gilded speaker's tag comes before the name; the server's own lines never have one
        let gilded = ChatLine { title: TITLE_GILDED, ..line("Bob", "") };
        assert_eq!(gilded.pieces("Me")[0], ("[Gilded] ".into(), GILDED_TAG, false));
        assert_eq!(gilded.pieces("Me")[1].0, "<Bob> ");
        assert_eq!(ChatLine { title: TITLE_GILDED, ..line("", "") }.pieces("Me")[0].1, 0xFFFF00);
    }

    #[test]
    fn help_call_link_is_clickable_but_ordinary_chat_is_not() {
        let mut line = ChatLine {
            name: "Bob".into(),
            recipient: "".into(),
            text: "is requesting help in Snake Pit. Accept the call or /visit them, or click here to join and help.".into(),
            name_color: 0,
            text_color: 0,
            stars: -1,
            title: 0,
            hard: 0,
            at: 0,
            reply: false,
        };
        assert!(line
            .pieces("Me")
            .iter()
            .any(|(piece, _, clickable)| piece == "click here to join and help" && *clickable));
        assert!(line.pieces("Me").iter().any(|(piece, _, _)| piece.ends_with("Snake Pit. Accept the call or /visit them, or ")));
        line.text = "click here to join and help".into();
        assert!(line.pieces("Me").iter().all(|(_, _, clickable)| !clickable));
    }

    #[test]
    fn slot_stats() {
        assert_eq!(slot_stat(0), 8);
        assert_eq!(slot_stat(11), 19);
        assert_eq!(slot_stat(12), 67);
        assert_eq!(slot_stat(19), 74);
        assert_eq!(slot_stat(20), 144);
        assert_eq!(slot_stat(23), 147);
    }

    #[test]
    fn cooldown_labels_count_down_cleanly() {
        assert_eq!(cooldown_label(5_001), "6");
        assert_eq!(cooldown_label(999), "0.9");
        assert_eq!(cooldown_label(850), "0.9");
    }
}
