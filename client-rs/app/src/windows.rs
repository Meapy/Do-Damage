//! The windows that open over the game: the one list of them, and what each does to the rest.
//!
//! Each window keeps its own state in `App`. What asks "is one open", "which has the keys" or
//! "close what a death closes" goes through this list, so a new window is added here once: the
//! compiler names every `match` it's missing from.

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Win {
    /// The Escape menu.
    Menu,
    Options,
    Changelog,
    Market,
    Forge,
    Vault,
    /// The Scrying Glass's big view.
    Glass,
    Quests,
    Pass,
    Community,
    Collection,
    PetPen,
    KeyPets,
    /// What to track in the realm.
    Track,
    /// An NPC's window or prompt.
    Npc,
    /// A death's replay, watched over the game.
    Replay,
}

use Win::*;

impl Win {
    pub const ALL: [Win; 16] = [Menu, Options, Changelog, Market, Forge, Vault, Glass, Quests, Pass, Community, Collection, PetPen, KeyPets, Track, Npc, Replay];

    /// Who gets the keys when several are open, first to last, after the replay, the glass and the
    /// chat line.
    pub const KEYS: [Win; 12] = [Market, Forge, Vault, Community, KeyPets, Track, Collection, PetPen, Pass, Quests, Options, Npc];

    /// Who gets the mouse wheel, before the realm's events list and the chat (the forge comes
    /// after those).
    pub const WHEEL: [Win; 9] = [Pass, Quests, Market, Collection, KeyPets, Track, Replay, Glass, Vault];

    /// Those over the quest log's pop-ups, which take no clicks under them.
    pub const OVER_TOASTS: [Win; 5] = [Quests, Pass, Track, Options, Menu];

    /// Those over the community goals' and the gold sale's banners.
    pub const OVER_BANNERS: [Win; 6] = [Community, Quests, Pass, Track, Options, Menu];

    /// Whether dying closes it.
    pub fn closes_at_death(self) -> bool {
        match self {
            Menu | Options | Market | Forge | Vault | Quests | Pass | Community | Collection | PetPen | KeyPets | Track | Npc => true,
            Changelog | Glass | Replay => false,
        }
    }

    /// Whether it's shut to a ghost at its grave: the server would refuse all it asks.
    pub fn closed_to_ghosts(self) -> bool {
        match self {
            Market | Forge | Vault | Collection | PetPen | KeyPets | Track | Npc => true,
            Menu | Options | Changelog | Glass | Quests | Pass | Community | Replay => false,
        }
    }
}

/// Whether a window is open. A macro, as `App::frame` asks while it holds other parts of the app.
macro_rules! is_open {
    ($app:expr, $window:expr) => {
        match $window {
            Win::Menu => $app.game_menu,
            Win::Options => $app.options_ui.open,
            Win::Changelog => $app.changelog.open,
            Win::Market => $app.market.open,
            Win::Forge => $app.forge.open,
            Win::Vault => $app.vault.open,
            Win::Glass => $app.glass.open,
            Win::Quests => $app.quests.open,
            Win::Pass => $app.pass.open,
            Win::Community => $app.community.open,
            Win::Collection => $app.collection.open,
            Win::PetPen => $app.pet_pen.open,
            Win::KeyPets => $app.key_pets.open,
            Win::Track => $app.track.open,
            Win::Npc => $app.npcs.window.is_some(),
            Win::Replay => $app.replay_over_game,
        }
    };
}

/// The first of these windows that's open; without a list, any of them.
macro_rules! open_window {
    ($app:expr) => {
        open_window!($app, Win::ALL)
    };
    ($app:expr, $windows:expr) => {
        $windows.into_iter().find(|w| is_open!($app, w))
    };
}

/// Closes a window without waiting for its own close button.
macro_rules! close_window {
    ($app:expr, $window:expr) => {
        match $window {
            Win::Menu => $app.game_menu = false,
            Win::Options => $app.options_ui.open = false,
            Win::Changelog => $app.changelog.open = false,
            Win::Market => $app.market.open = false,
            Win::Forge => $app.forge.open = false,
            Win::Vault => $app.vault.open = false,
            Win::Glass => $app.glass.close(),
            Win::Quests => $app.quests.open = false,
            Win::Pass => $app.pass.close(),
            Win::Community => $app.community.open = false,
            Win::Collection => $app.collection.open = false,
            Win::PetPen => $app.pet_pen.open = false,
            Win::KeyPets => $app.key_pets.open = false,
            Win::Track => $app.track.open = false,
            Win::Npc if $app.npcs.window.is_some() => $app.npcs.close(),
            Win::Npc => {}
            Win::Replay => $app.replay_over_game = false,
        }
    };
}

/// The clicks since the last frame that pressed (not let go), for the window that has the mouse:
/// nothing under it sees them, nor the button held.
pub fn take_presses(clicks: &mut Vec<(bool, (f64, f64))>, mouse_down: &mut bool) -> Vec<(f64, f64)> {
    *mouse_down = false;
    std::mem::take(clicks).into_iter().filter_map(|(down, pos)| down.then_some(pos)).collect()
}
