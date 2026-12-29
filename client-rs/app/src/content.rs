//! The game's own text in the player's language: the names and descriptions in its data, and what
//! the servers send (`i18n` has the client's own lines). The servers speak English; what they
//! send is put into the language in use once, as it arrives (`localise`), and the names in the game
//! data once, when the language's table is there (`GameData::rename`), so drawing costs nothing.
//!
//! A language's table is a file of its own (`assets/lang/<code>.json`, the manifest's `texts`), loaded
//! when the language is picked: `names` and `lines`, English to the language's own. A line the
//! servers fill in has numbered holes ("{0} has joined."); `said` finds which line a finished one
//! was made from. What a table lacks stays in English. tools/lang_content.py lists what there is.

use crate::i18n;
use bsk_proto::{PassCosmetic, PassReward, ServerMessage};
use rustc_hash::{FxHashMap, FxHashSet};
use std::io::Write;
use std::sync::atomic::{AtomicBool, AtomicU32, Ordering};
use std::sync::{Mutex, OnceLock};

struct Table {
    names: FxHashMap<&'static str, &'static str>,
    lines: FxHashMap<&'static str, &'static str>,
    /// The lines with holes, by their first letters (`start`), the most specific first; and those
    /// starting with a hole.
    holed: FxHashMap<[u8; 2], Vec<Holed>>,
    open: Vec<Holed>,
}

/// A line with holes: what stands between them, and its translation.
struct Holed {
    /// The hole after each part but the last.
    holes: Vec<usize>,
    parts: Vec<&'static str>,
    to: &'static str,
}

static TABLES: [OnceLock<Table>; i18n::LANGUAGES.len()] = [const { OnceLock::new() }; i18n::LANGUAGES.len()];
/// The languages whose file has been asked for, a bit each.
static ASKED: AtomicU32 = AtomicU32::new(0);
/// Items, monsters and places keep their English names (Options).
static ENGLISH_NAMES: AtomicBool = AtomicBool::new(false);

pub fn set_english_names(on: bool) {
    ENGLISH_NAMES.store(on, Ordering::Relaxed);
}

/// The language whose file is needed and hasn't been asked for: its code.
pub fn wanted() -> Option<&'static str> {
    let i = i18n::index();
    (i != 0 && ASKED.fetch_or(1 << i, Ordering::Relaxed) & (1 << i) == 0).then(|| i18n::LANGUAGES[i].code)
}

/// A language's file has come.
pub fn add(code: &str, json: &[u8]) -> Result<(), String> {
    let i = i18n::LANGUAGES.iter().position(|l| l.code == code).ok_or("no such language")?;
    #[derive(serde::Deserialize)]
    struct File {
        names: std::collections::HashMap<String, String>,
        lines: std::collections::HashMap<String, String>,
    }
    let file: File = serde_json::from_slice(json).map_err(|e| e.to_string())?;
    // kept for good: a player picks a language or two
    let keep = |m: std::collections::HashMap<String, String>| -> FxHashMap<&'static str, &'static str> {
        m.into_iter().map(|(k, v)| (&*k.leak(), &*v.leak())).collect()
    };
    let _ = TABLES[i].set(Table::new(keep(file.names), keep(file.lines)));
    Ok(())
}

/// Changes whenever names would read differently: the language, its table's coming, the option.
pub fn stamp() -> (usize, bool, bool) {
    (i18n::index(), table().is_some(), ENGLISH_NAMES.load(Ordering::Relaxed))
}

fn table() -> Option<&'static Table> {
    TABLES[i18n::index()].get()
}

/// "{0} of {1}" as its parts and holes.
fn parts(line: &str) -> (Vec<&str>, Vec<usize>) {
    let (mut parts, mut holes) = (Vec::new(), Vec::new());
    let (mut from, mut at) = (0, 0);
    while let Some(open) = line[at..].find('{').map(|o| at + o) {
        let close = line[open..].find('}').map(|c| open + c);
        match close.and_then(|c| line[open + 1..c].parse().ok().map(|n| (c, n))) {
            Some((c, n)) => {
                parts.push(&line[from..open]);
                holes.push(n);
                (from, at) = (c + 1, c + 1);
            }
            None => at = open + 1,
        }
    }
    parts.push(&line[from..]);
    (parts, holes)
}

fn start(line: &str) -> Option<[u8; 2]> {
    line.as_bytes().first_chunk().copied()
}

impl Holed {
    fn letters(&self) -> usize {
        self.parts.iter().flat_map(|p| p.chars()).filter(|c| c.is_alphabetic()).count()
    }

    /// What fills the holes, by their numbers, when `line` was made from this one.
    fn read<'a>(&self, line: &'a str) -> Option<Vec<(usize, &'a str)>> {
        let (last, middle) = self.parts.split_last()?;
        let mut rest = line.strip_prefix(*middle.first()?)?.strip_suffix(last)?;
        let mut out = Vec::with_capacity(self.holes.len());
        for (hole, next) in self.holes.iter().zip(&middle[1..]) {
            let at = rest.find(next)?;
            out.push((*hole, &rest[..at]));
            rest = &rest[at + next.len()..];
        }
        out.push((*self.holes.last()?, rest));
        Some(out)
    }
}

impl Table {
    fn new(names: FxHashMap<&'static str, &'static str>, mut lines: FxHashMap<&'static str, &'static str>) -> Self {
        // (looked up without the space around them: `said` puts that back)
        let spaced: Vec<_> = lines.iter().filter(|(en, _)| en.trim() != **en).map(|(en, to)| (en.trim(), to.trim())).collect();
        for (en, to) in spaced {
            lines.entry(en).or_insert(to);
        }
        let mut t = Table { names, lines, holed: FxHashMap::default(), open: Vec::new() };
        for (&en, &to) in t.lines.iter().filter(|(en, _)| en.trim() == **en) {
            let (parts, holes) = parts(en);
            let h = Holed { holes, parts, to };
            // (a line of hardly more than holes would read as anything; "9 May" is one hole)
            if h.holes.is_empty() || h.letters() < if h.holes.len() == 1 { 3 } else { 4 } {
                continue;
            }
            match start(h.parts[0]) {
                Some(s) => t.holed.entry(s).or_default().push(h),
                None => t.open.push(h),
            }
        }
        for list in t.holed.values_mut().chain([&mut t.open]) {
            list.sort_by_cached_key(|h| (std::cmp::Reverse(h.letters()), h.parts.concat()));
        }
        t
    }

    /// The line as it is, here or among the client's own (which these leave out).
    fn exact<'a>(&self, en: &'a str) -> Option<&'a str> {
        self.lines.get(en).or_else(|| self.names.get(en)).copied().or_else(|| Some(i18n::tr(en)).filter(|own| *own != en))
    }

    fn said(&self, en: &str, depth: u8) -> Option<String> {
        if let Some(to) = self.exact(en) {
            return Some(to.to_owned());
        }
        if depth == 0 {
            return None;
        }
        // (the space around a piece stays)
        let bare = en.trim();
        if bare.len() < en.len() {
            let at = en.find(bare)?;
            return Some(format!("{}{}{}", &en[..at], self.said(bare, depth)?, &en[at + bare.len()..]));
        }
        self.filled(en, depth).or_else(|| self.list(en, depth)).or_else(|| {
            // "Crowd Pleaser: Clear 5 Arena waves. [0/5]": how far along it is, after it
            let (what, count) = en.strip_suffix(']')?.rsplit_once(" [")?;
            let inside = self.said(count, depth - 1).unwrap_or_else(|| count.to_owned());
            Some(format!("{} [{inside}]", self.said(what, depth)?))
        }).or_else(|| {
            // "Weekly Fame: #1 Bob (200)": what it's about, where the rest may be anything
            let (label, rest) = en.split_once(": ")?;
            let label = self.exact(label)?;
            let rest = self.said(rest, depth - 1).unwrap_or_else(|| {
                untranslated(rest);
                rest.to_owned()
            });
            Some(self.lines.get("{0}: {1}")?.replace("{0}", label).replace("{1}", &rest))
        })
    }

    /// "potions, and pets": things with their names, joined as the language joins them.
    fn list(&self, en: &str, depth: u8) -> Option<String> {
        ["{0}, and {1}", "{0} and {1}", "{0}, {1}"].iter().find_map(|join| {
            let (parts, _) = parts(join);
            let (a, b) = en.split_once(parts[1])?;
            Some(self.lines.get(join)?.replace("{0}", &self.said(a, depth)?).replace("{1}", &self.said(b, depth)?))
        })
    }

    /// A line of the table's with its holes filled in.
    fn filled(&self, en: &str, depth: u8) -> Option<String> {
        let near = start(en).and_then(|s| self.holed.get(&s)).into_iter().flatten();
        let (h, filled) = near.chain(&self.open).find_map(|h| Some((h, h.read(en)?)))?;
        let (parts, holes) = parts(h.to);
        let mut out = parts[0].to_owned();
        for (hole, part) in holes.iter().zip(&parts[1..]) {
            if let Some((_, v)) = filled.iter().find(|(n, _)| n == hole) {
                out += &self.said(v, depth - 1).unwrap_or_else(|| (*v).to_owned());
            }
            out += part;
        }
        Some(out)
    }
}

/// An item's, monster's or place's name.
pub fn name(en: &str) -> &str {
    if ENGLISH_NAMES.load(Ordering::Relaxed) {
        return en;
    }
    table().and_then(|t| t.names.get(en)).copied().unwrap_or_else(|| i18n::tr(en))
}

/// An object's own name as the server sent it, which may count something after it ("Pirate Cave (3/85)").
pub fn object_name(en: &str) -> String {
    // a rare foe that speaks says so before its name ("Legendary Medusa")
    for rank in ["Legendary ", "Epic ", "Rare "] {
        if let (Some(rest), Some(t)) = (en.strip_prefix(rank), table()) {
            if !t.names.contains_key(en) && t.names.contains_key(rest) {
                return format!("{}{}", i18n::tr(rank), name(rest));
            }
        }
    }
    match en.find(" (") {
        Some(at) if table().is_some_and(|t| !t.names.contains_key(en)) => format!("{}{}", name(&en[..at]), &en[at..]),
        _ => name(en).to_owned(),
    }
}

/// A fixed line of the game's data: a description, a power.
pub fn line(en: &str) -> &str {
    table().and_then(|t| t.exact(en)).unwrap_or(en)
}

/// Notes a line the table lacks in the file `BSK_UNTRANSLATED` names (desktop), once a run, to find
/// what to add. Never in the log: a line can name players, and people share their logs.
fn untranslated(en: &str) {
    static FILE: OnceLock<Option<Mutex<(std::fs::File, FxHashSet<String>)>>> = OnceLock::new();
    let file = FILE.get_or_init(|| {
        let path = std::env::var_os("BSK_UNTRANSLATED")?;
        let file = std::fs::File::create(&path).inspect_err(|e| log::warn!("BSK_UNTRANSLATED: {e}")).ok()?;
        Some(Mutex::new((file, FxHashSet::default())))
    });
    if let Some(mut noted) = file.as_ref().and_then(|f| f.lock().ok()) {
        if noted.1.insert(en.to_owned()) {
            let _ = writeln!(noted.0, "{en}");
        }
    }
}

/// A line the servers wrote, whatever they filled it in with. Several at once ("One. Two.", or on
/// lines of their own) are each found.
pub fn said(en: &str) -> String {
    let Some(t) = table() else { return en.to_owned() };
    let found = t.said(en, 3).or_else(|| {
        if en.contains('\n') {
            return Some(en.split('\n').map(said).collect::<Vec<_>>().join("\n"));
        }
        let (mut out, mut some) = (String::new(), false);
        let mut rest = en.trim();
        while !rest.is_empty() {
            let end = rest.match_indices(". ").chain(rest.match_indices("! ")).chain(rest.match_indices("? ")).map(|(i, _)| i + 1).min().unwrap_or(rest.len());
            if !out.is_empty() && !i18n::current().wide_marks {
                out.push(' ');
            }
            // (one the table lacks stays among those it has)
            let one = t.said(&rest[..end], 3);
            some |= one.is_some();
            if one.is_none() {
                untranslated(&rest[..end]);
            }
            out += one.as_deref().unwrap_or(&rest[..end]);
            rest = rest[end..].trim_start();
        }
        some.then_some(out)
    });
    found.unwrap_or_else(|| {
        let own = i18n::tr(en);
        if own == en && en.chars().any(char::is_alphabetic) {
            untranslated(en);
        }
        own.to_owned()
    })
}

/// Puts what a message says to the player into the language in use. Chat (`Text`) and the words over
/// things (`Notification`) are left to `Game`, which reads the English first.
pub fn localise(msg: &mut ServerMessage) {
    if table().is_none() {
        return;
    }
    let put = |s: &mut String| *s = said(s);
    let place = |s: &mut String| *s = object_name(s);
    let rewards = |l: &mut Vec<PassReward>| l.iter_mut().for_each(|r| r.name = said(&r.name));
    let looks = |l: &mut Vec<PassCosmetic>| l.iter_mut().for_each(|c| c.name = said(&c.name));
    match msg {
        ServerMessage::Failure(m) => put(&mut m.description),
        ServerMessage::Reconnect(m) => place(&mut m.name),
        ServerMessage::MapInfo(m) => place(&mut m.display_name),
        ServerMessage::Death(m) => place(&mut m.killed_by),
        ServerMessage::BuyResult(m) => put(&mut m.result_string),
        ServerMessage::NameResult(m) => put(&mut m.error_text),
        ServerMessage::GuildResult(m) => put(&mut m.error_text),
        ServerMessage::TradeDone(m) => put(&mut m.description),
        ServerMessage::ForgeResult(m) => put(&mut m.message),
        ServerMessage::QuestResult(m) => put(&mut m.message),
        ServerMessage::QuestNotice(m) => {
            put(&mut m.title);
            put(&mut m.text);
        }
        ServerMessage::ImprintResult(m) => put(&mut m.message),
        ServerMessage::MarketResult(m) => put(&mut m.message),
        ServerMessage::VisitRequest(m) => place(&mut m.world),
        ServerMessage::CommunityNotice(m) => {
            put(&mut m.title);
            put(&mut m.text);
        }
        ServerMessage::PetPen(m) => put(&mut m.message),
        ServerMessage::RealmforgeResult(m) => put(&mut m.message),
        ServerMessage::CorruptResult(m) => put(&mut m.message),
        ServerMessage::SpectateInfo(m) => place(&mut m.world),
        ServerMessage::PassResult(m) => {
            put(&mut m.message);
            rewards(&mut m.rewards.0);
        }
        ServerMessage::Crucible(m) => put(&mut m.text),
        ServerMessage::GuideLine(m) => put(&mut m.text),
        ServerMessage::KeyPets(m) => put(&mut m.message),
        ServerMessage::DeathFame(m) => m.lines.0.iter_mut().for_each(|l| {
            put(&mut l.name);
            put(&mut l.description);
        }),
        ServerMessage::RealmEvents(m) => m.entries.0.iter_mut().for_each(|e| place(&mut e.name)),
        ServerMessage::NexusPlaces(m) => m.places.0.iter_mut().for_each(|p| place(&mut p.name)),
        ServerMessage::Collection(m) => m.groups.0.iter_mut().for_each(|g| g.name = said(&g.name)),
        ServerMessage::ArenaRound(m) => m.rounds.0.iter_mut().for_each(|r| put(&mut r.title)),
        ServerMessage::QuestsData(m) => {
            m.ranks.0.iter_mut().for_each(|r| put(&mut r.name));
            for q in &mut m.quests.0 {
                put(&mut q.title);
                put(&mut q.text);
            }
            for a in &mut m.achievements.0 {
                put(&mut a.category);
                put(&mut a.title);
                put(&mut a.text);
            }
            for g in m.gifts.iter_mut().flat_map(|g| &mut g.0) {
                put(&mut g.title);
                put(&mut g.text);
            }
            for f in m.first_steps.iter_mut().flat_map(|f| &mut f.0) {
                put(&mut f.title);
                put(&mut f.text);
            }
        }
        ServerMessage::CommunityData(m) => {
            for g in &mut m.goals.0 {
                put(&mut g.title);
                put(&mut g.text);
            }
        }
        ServerMessage::PassData(m) => {
            put(&mut m.season_name);
            put(&mut m.next_name);
            m.last_name.iter_mut().for_each(put);
            for t in &mut m.tiers.0 {
                rewards(&mut t.free.0);
                rewards(&mut t.gilded.0);
            }
            rewards(&mut m.cache.0);
            looks(&mut m.auras.0);
            looks(&mut m.colors.0);
            m.pet_effects.iter_mut().for_each(|l| looks(&mut l.0));
            for l in [&mut m.prizes, &mut m.last_paid, &mut m.next_prizes] {
                l.iter_mut().for_each(|l| rewards(&mut l.0));
            }
        }
        _ => {}
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn table_of(names: &[(&'static str, &'static str)], lines: &[(&'static str, &'static str)]) -> Table {
        Table::new(names.iter().copied().collect(), lines.iter().copied().collect())
    }

    #[test]
    fn a_finished_line_is_found() {
        let t = table_of(
            &[("Medusa", "Medusa (de)"), ("Pirate Cave", "Piratenhöhle")],
            &[
                ("{0} has been killed by {1}!", "{1} hat {0} getötet!"),
                ("{0} has been killed by {1} in {2}!", "{1} hat {0} in {2} getötet!"),
                ("{0} minute{1} left", "Noch {0} Min."),
                ("{0}: {1}", "nie"),
                ("Fool!", "Narr!"),
            ],
        );
        assert_eq!(t.said("Fool!", 2).as_deref(), Some("Narr!"));
        assert_eq!(t.said("Bob has been killed by Medusa!", 2).as_deref(), Some("Medusa (de) hat Bob getötet!"));
        // the most specific line wins
        assert_eq!(t.said("Bob has been killed by Medusa in Pirate Cave!", 2).as_deref(), Some("Medusa (de) hat Bob in Piratenhöhle getötet!"));
        // a hole a language has no use for
        assert_eq!(t.said("5 minutes left", 2).as_deref(), Some("Noch 5 Min."));
        // a list, joined the language's way
        let t2 = table_of(&[("Medusa", "Medusa (de)")], &[("{0}, and {1}", "{0} und {1}"), ("{0} drop twice", "{0} fallen doppelt"), ("{0} May", "{0}. Mai"), ("Potions", "Tränke")]);
        assert_eq!(t2.said("Potions drop twice, and Medusa", 2).as_deref(), Some("Tränke fallen doppelt und Medusa (de)"));
        assert_eq!(t2.said("9 May", 2).as_deref(), Some("9. Mai"));
        assert_eq!(t2.said(" Medusa", 2).as_deref(), Some(" Medusa (de)"));
        assert_eq!(t2.said("Bob, and Ann", 2), None);
        let t3 = table_of(&[], &[("  {0} for {1} gold", "  {0} für {1} Gold"), ("{0}: {1}", "{0} : {1}"), ("Weekly Fame", "Wochenruhm")]);
        assert_eq!(t3.said("  Hat for 5 gold", 2).as_deref(), Some("  Hat für 5 Gold"));
        assert_eq!(t3.said("Weekly Fame: #1 Bob", 2).as_deref(), Some("Wochenruhm : #1 Bob"));
        assert_eq!(t3.said("Bob: hi", 2), None);
        assert_eq!(t3.said("  Weekly Fame: Hat for 5 gold [0/5]", 2).as_deref(), Some("  Wochenruhm : Hat für 5 Gold [0/5]"));
        // all holes: would be anything
        assert_eq!(t.said("Bob: hi", 2), None);
    }

    /// Every language's file reads, has the same holes in each line and only letters its fonts have.
    #[test]
    fn files_are_sound() {
        let root = concat!(env!("CARGO_MANIFEST_DIR"), "/../../assets/");
        let manifest: serde_json::Value = serde_json::from_str(include_str!("../../../assets/manifest.json")).unwrap();
        let fonts = bsk_assets::Manifest::parse(include_bytes!("../../../assets/manifest.json")).unwrap().fonts;
        let font = |f: &str| ab_glyph::FontArc::try_from_vec(std::fs::read(format!("{root}{f}")).unwrap()).unwrap();
        let has = |f: &ab_glyph::FontArc, c: char| ab_glyph::Font::glyph_id(f, c).0 != 0;
        let myriad = font(&fonts.regular);
        for l in &i18n::LANGUAGES[1..] {
            let path = manifest["texts"][l.code].as_str().unwrap_or_else(|| panic!("no texts for {}", l.code));
            let file: serde_json::Value = serde_json::from_slice(&std::fs::read(format!("{root}{path}")).unwrap()).unwrap();
            for (en, to) in file["lines"].as_object().unwrap() {
                let to = to.as_str().unwrap();
                let (_, mut a) = parts(en);
                let (_, mut b) = parts(to);
                a.sort();
                a.dedup();
                b.sort();
                b.dedup();
                assert!(!to.is_empty() && b.iter().all(|n| a.contains(n)), "{}: {en:?}: {to:?}", l.code);
            }
            // what can't be drawn, in the language's font or the one for other Latin letters
            let own = fonts.others.iter().find(|f| f.name == l.font.unwrap_or("latin")).map(|f| font(&f.regular)).unwrap();
            let said = ["names", "lines"].iter().flat_map(|k| file[k].as_object().unwrap().values()).flat_map(|v| crate::text::shaped(v.as_str().unwrap()).chars().collect::<Vec<_>>());
            let lost: std::collections::BTreeSet<char> = said.filter(|&c| c != '\n' && !has(&myriad, c) && !has(&own, c)).collect();
            assert!(lost.is_empty(), "{}: no font has {lost:?} (run tools/build_fonts.py)", l.code);
            assert!(file["names"].as_object().unwrap().values().all(|v| v.as_str().is_some_and(|v| !v.trim().is_empty())), "{}: an empty name", l.code);
        }
    }
}
