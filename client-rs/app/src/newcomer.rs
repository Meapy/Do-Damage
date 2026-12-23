//! A new account's First Steps (the world server's `QuestTracker.TickNewcomer`), and the Lantern
//! Company's guide who leads them (`core/adventurers/Guides.cs`): a small box at the top left,
//! under the realm's events, with the guide's face, what to do next, how far along it is, what it
//! pays and, where a command does it, a button for that. One step shows at a time; its header
//! folds it away (the setting keeps that) and it folds by itself beside a boss. Only the header
//! and the button take clicks: shots at the box's corner still go. The quest log's First Steps
//! tab lists them all, and sends the guide away or has them back. A mark over the guide says
//! there's something to talk about, and an arrow at the view's edge where they are. It all goes
//! once the last step, a lantern of our own, is done.
//!
//! The server sends each step's id, English words and numbers (`QuestsData::first_steps`), and
//! each of the guide's lines by its id (`GuideLine`); the ones this client knows have their words
//! here, for every language. Change them together with `resources/data/quests.json` ("newcomer"
//! and "guideLines").

use bsk_proto::{FirstStepInfo, GuideState, QuestsData};

use crate::hud::{self, Layout, Ui};
use crate::i18n::{tf, tr};
use crate::quests::{inside, progress_bar, reward_row, rewards_width};
use crate::theme::{self, color, Kind};

/// The box's width (the realm events'), and its header, HUD units.
const WIDTH: f32 = 250.0;
const HEADER: f32 = 24.0;

/// The object of the first of the Lantern Company (`Company.Names`), the others after it
/// (tools/draw_company.py), and how many they are.
const COMPANY: u16 = 0xF200;
const COMPANY_SIZE: u8 = 8;
/// The level the later steps ask for, and from which of them.
const GROWN: i32 = 20;

/// Where we are and how we're doing, for the box.
#[derive(Clone, Copy, Debug)]
pub struct Here<'a> {
    /// The world's map.
    pub map: &'a str,
    pub level: i32,
    /// Under two fifths of our health.
    pub low: bool,
    /// Who of the Company is guiding us, if anyone.
    pub guide: Option<u8>,
    /// The key set to go to the Nexus (empty: none to name).
    pub nexus_key: &'a str,
}

/// What a click on the box asks for.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Act {
    /// Fold or unfold it.
    Fold,
    /// Back to the Nexus.
    Nexus,
    /// Say a command.
    Say(&'static str),
}

/// The steps, while we're on them.
#[derive(Clone, Copy)]
pub struct Steps<'a> {
    pub all: &'a [FirstStepInfo],
    /// The one to do now, and how far along it is.
    pub at: usize,
    pub progress: i32,
    /// We're a guest: the rewards wait until we register.
    pub held: bool,
}

/// The steps in the server's data (none from an older server, or once they're done).
pub fn steps(d: &QuestsData) -> Option<Steps<'_>> {
    let all = &d.first_steps.as_ref()?[..];
    let at = d.first_step_at? as usize;
    (at < all.len()).then(|| Steps { all, at, progress: d.first_step_progress.unwrap_or(0), held: d.first_steps_held.unwrap_or(false) })
}

/// A step's title: ours if we know the step, else the server's.
pub fn title(step: &FirstStepInfo) -> String {
    match step.id.as_str() {
        "gear" => tr("A friendly face").into(),
        "level10" => tr("First levels").into(),
        "level20" => tr("All grown up").into(),
        "nexus" => tr("The way out").into(),
        "vault" => tr("Safe keeping").into(),
        "gods" => tr("Godslayer").into(),
        "sprite" => tr("The bright place").into(),
        "elder" => tr("The Elder door").into(),
        "raise" => tr("Get up again").into(),
        "lantern" => tr("Your own lantern").into(),
        _ => step.title.clone(),
    }
}

/// What to do for a step. `key`: the one set to go to the Nexus, named instead of /nexus (empty:
/// none to name, on a phone or with none set).
pub fn text(step: &FirstStepInfo, key: &str) -> String {
    let n = step.goal;
    match step.id.as_str() {
        "gear" => tr("Talk to Tilly by the spawn, or type /gear: your starter gear is free.").into(),
        "level10" => tf!("Reach level {n}: shoot the XP ducks on the pond by the spawn, or go hunting in the realm. Experience counts double for now.", n),
        "level20" => tf!("Reach level {n}: type /realm, or walk onto the realm portal. Begin at the shore, and go further in as you grow.", n),
        "nexus" if !key.is_empty() => tf!("Go back to the Nexus: press {key}. Do it whenever your health runs low, as death is for good.", key),
        "nexus" => tr("Go back to the Nexus: type /nexus. Do it whenever your health runs low, as death is for good.").into(),
        "vault" => tr("Type /vault. What you store there outlives your characters, and your rewards come to its gift chest.").into(),
        "gods" => tf!("Defeat {n} gods: type /godlands to reach them, and stay near other players.", n),
        "sprite" => tr("Beat Limon the Sprite God: Dorrin takes you to a Sprite World of your own.").into(),
        "elder" => tr("Drink Dorrin's potion, then beat Elder Limon: Morrow takes you to an Elder Sprite World of your own.").into(),
        "raise" => tr("Stand by Elder Limon's remains and use Morrow's Relic. He rises Empowered: beat him again, with the whole Company.").into(),
        "lantern" => tr("The Lantern Company waits round the Nexus spawn: talk to Tilly.").into(),
        _ => step.text.clone(),
    }
}

/// What a guide says: our words for the line, else the server's English. `key`: as in `text`.
pub fn line(id: &str, n: i32, english: &str, key: &str) -> String {
    match id {
        "gear.open" => tr("Oh! A new one! Hello! Come here, you can't go out dressed like that.").into(),
        "gear.nudge" => tr("Over here! By the spawn! I'm waving!").into(),
        "gear.done" => tr("Look at you! That's the best gear I've ever seen. It's all the best.").into(),
        "level10.open" => tf!("See the ducks? They don't mind. Shoot some till you're level {n}.", n),
        "level10.nudge" => tr("More ducks! There are always more ducks. Or try /realm!").into(),
        "level10.done" => tf!("Level {n}! I'm so proud. Go and find Bram, he counts people.", n),
        "level20.open" => tr("One. Just the one of you? One. Right. Follow me, and don't fall in the pond.").into(),
        "level20.portal" => tr("In you go. That's one. I'll write that down.").into(),
        "level20.realm" => tr("Tracks. Easy ones, here by the water. Further in when you're ready.").into(),
        "level20.nudge" => tr("Shoot what's near. Then a bit further.").into(),
        "level20.done" => tf!("Level {n}. There's nothing left for me to teach you. Except quiet.", n),
        "nexus.open" if !key.is_empty() => tf!("You're scuffed. Home first, heroics later: press {key}.", key),
        "nexus.open" => tr("You're scuffed. Home first, heroics later: type /nexus.").into(),
        "nexus.nudge" if !key.is_empty() => tf!("Press {key}, dear. It works from anywhere.", key),
        "nexus.nudge" => tr("/nexus, dear. It works from anywhere.").into(),
        "nexus.done" => tr("There. Do that every time it goes badly. Nobody comes back from too late.").into(),
        "vault.open" => tr("Found your vault. It was like this. Type /vault.").into(),
        "vault.nudge" => tr("I haven't touched anything.").into(),
        "vault.done" => tr("What's in here stays, even when you don't. Presents come to that chest. Go on, look.").into(),
        "gods.open" => tf!("Gods, my dear. {n} of them. Large, cross, and best met in company. Type /godlands.", n),
        "gods.nudge" => tr("Was it fire? I think it was fire.").into(),
        "gods.done" => tf!("{n}! Or six. No, {n}. Now, Dorrin has an idea. I'm sorry in advance.", n),
        "sprite.open" => tr("SPRITES! I know exactly where they live. Talk to me and we're off. You go first, though.").into(),
        "sprite.nudge" => tr("Left. No. The other left.").into(),
        "sprite.done" => tr("HA! Did you see us? Mostly you. Here, drink this before you meet his older brother.").into(),
        "elder.open" => tr("You've met Limon. Lovely. He has an Elder form, and I have a relic. Drink up, then talk to me.").into(),
        "elder.nudge" => tr("Mind his shots, and stay near Sister Oda. She has bandages.").into(),
        "elder.done" => tr("Down he goes! Now for the good part. Stand by him and use the relic.").into(),
        "raise.open" => tr("There he lies. Take your time, get your breath back, then use the relic beside him.").into(),
        "raise.nudge" => tr("Remains don't raise themselves. Well. Some do.").into(),
        "raise.fight" => tr("Rise and shine, Limon! Everyone, lanterns up!").into(),
        "raise.done" => tr("Twice in one day. He'll never forgive you. I'm delighted.").into(),
        "lantern.open" => tr("We all got you something. Well, we all carried it a bit. Come here!").into(),
        "lantern.nudge" => tr("It's a surprise! It's glowing! I've said too much!").into(),
        "lantern.done" => tr("It's a lantern. It follows you. You're one of us now.").into(),
        "warn" if !key.is_empty() => tf!("Out! Press {key}, now!", key),
        "warn" => tr("Out! Type /nexus, now!").into(),
        "death" => tr("First one? They get nicer. What's in your vault is still yours, and /gear works again.").into(),
        "level" => tf!("Level {n} first, my friend. Limon only fights grown-ups.", n),
        "rescue" if !key.is_empty() => tf!("I had one of those. Next time is for good. Press {key} sooner, dear.", key),
        "rescue" => tr("I had one of those. Next time is for good. Type /nexus sooner, dear.").into(),
        _ => english.to_owned(),
    }
}

/// The button that does a step, or takes us where it's done; out of a realm when we're about to
/// die there.
fn button(id: &str, here: Here) -> Option<(&'static str, Act, Kind)> {
    let safe = matches!(here.map, "Nexus" | "Vault");
    let small = matches!(id, "gear" | "level10" | "level20" | "nexus" | "vault" | "gods");
    if here.low && !safe && small {
        return Some((tr("To the Nexus"), Act::Nexus, Kind::Danger));
    }
    let (label, act) = match id {
        "gear" if here.map == "Nexus" => (tr("Get my gear"), Act::Say("/gear")),
        "gear" | "nexus" => (tr("To the Nexus"), Act::Nexus),
        "level20" if safe => (tr("To the realm"), Act::Say("/realm")),
        "vault" => (tr("To the vault"), Act::Say("/vault")),
        "gods" => (tr("To the Godlands"), Act::Say("/godlands")),
        // up to level 20 again first, after a death
        "sprite" | "elder" | "raise" if here.level < GROWN => return safe.then_some((tr("To the realm"), Act::Say("/realm"), Kind::Primary)),
        "sprite" if here.map == "Sprite World" => return None,
        "elder" | "raise" if here.map == "Elder Sprite World" => return None,
        "sprite" | "elder" | "raise" => (tr("Take me there"), Act::Say("/guide go")),
        "lantern" if here.map == "Nexus" => (tr("Talk to Tilly"), Act::Say("/guide talk")),
        "lantern" => (tr("To the Nexus"), Act::Nexus),
        _ => return None,
    };
    Some((label, act, Kind::Primary))
}

/// The box: where it was last drawn, for clicks.
#[derive(Default)]
pub struct Panel {
    hits: Vec<(Act, [f32; 4])>,
}

impl Panel {
    /// Not drawn this frame: no clicks.
    pub fn hide(&mut self) {
        self.hits.clear();
    }

    /// What a click asks for; `None` when it isn't on the box.
    pub fn click(&self, pos: (f64, f64)) -> Option<Act> {
        self.hits.iter().find(|(_, r)| inside(*r, pos)).map(|(a, _)| *a)
    }

    /// Draws the box from `y0` down; returns how far down it reaches. 
    #[allow(clippy::too_many_arguments)]
    pub fn draw(&mut self, ui: &mut Ui, lay: &Layout, y0: f32, folded: bool, steps: Steps, here: Here, mouse: (f64, f64)) -> f32 {
        self.hits.clear();
        let s = lay.s;
        let step = &steps.all[steps.at];
        let (x, w, pad) = (lay.left(), WIDTH * s, 8.0 * s);
        let (big, small) = (lay.font(13.0), lay.font(11.0));
        let line = small * 1.3;
        // the guide's face beside the title and its words
        let face = if folded { None } else { here.guide.filter(|&g| g < COMPANY_SIZE) };
        let indent = if face.is_some() { 40.0 * s } else { 0.0 };
        let mut lines = if folded { Vec::new() } else { crate::npc::wrap(ui, &text(step, here.nexus_key), small, w - 2.0 * pad - indent) };
        if !folded && here.level < GROWN && matches!(step.id.as_str(), "sprite" | "elder" | "raise") {
            lines.extend(crate::npc::wrap(ui, &tf!("Reach level {n} first.", n = GROWN), small, w - 2.0 * pad - indent));
        }
        let held = if folded || !steps.held { Vec::new() } else { crate::npc::wrap(ui, tr("Register to collect: your rewards wait for you."), small, w - 2.0 * pad) };
        let doing = button(&step.id, here).filter(|_| !folded);
        let counted = step.goal > 1;
        let mut h = HEADER * s;
        if !folded {
            h += big * 1.4 + (lines.len() + held.len()) as f32 * line + 46.0 * s;
            if counted {
                h += 18.0 * s;
            }
        }
        let r = [x, y0, w, h];
        hud::hud_box(ui, r, s);

        let head = [x, y0, w, HEADER * s];
        let over = inside(head, mouse);
        let size = lay.font(12.0);
        let count = format!("{} / {}", steps.at + 1, steps.all.len());
        let cw = ui.measure(&count, size, true);
        ui.label_fit(tr("First Steps"), x + pad, y0 + 5.0 * s, w - cw - 36.0 * s, size, true, if over { color::TEXT } else { color::GOLD });
        ui.label(&count, x + w - cw - 22.0 * s, y0 + 5.0 * s, size, true, color::TEXT);
        ui.label(if folded { "+" } else { "-" }, x + w - 14.0 * s, y0 + 4.0 * s, size, true, color::TEXT_DIM);
        self.hits.push((Act::Fold, head));
        if folded {
            return y0 + h;
        }

        let mut y = y0 + HEADER * s;
        if let Some(who) = face {
            hud::object_icon(ui, COMPANY + who as u16, x + pad + 17.0 * s, y + 21.0 * s, 32.0 * s);
        }
        ui.label_fit(&title(step), x + pad + indent, y, w - 2.0 * pad - indent, big, true, color::TEXT);
        y += big * 1.4;
        for l in &lines {
            ui.label(l, x + pad + indent, y, small, false, color::TEXT_DIM);
            y += line;
        }
        if counted {
            // (the bar writes its numbers after itself)
            progress_bar(ui, [x + pad, y + 4.0 * s, w - 90.0 * s, 9.0 * s], steps.progress, step.goal, false, s);
            y += 18.0 * s;
        }
        for l in &held {
            ui.label(l, x + pad, y, small, false, color::ACCENT_HI);
            y += line;
        }
        // what it pays, small, and the button beside it
        let cy = y + 22.0 * s;
        let room = if doing.is_some() { w - 128.0 * s } else { w - 2.0 * pad };
        let k = s * (room / rewards_width(ui, &step.rewards, s).max(1.0)).min(0.85);
        reward_row(ui, &step.rewards, x + pad, cy, k, mouse, steps.held, &mut None);
        if let Some((label, act, kind)) = doing {
            let b = [x + w - 112.0 * s, cy - 13.0 * s, 104.0 * s, 26.0 * s];
            ui.button(b, label, kind, inside(b, mouse), s * 0.8);
            self.hits.push((act, b));
        }
        y0 + h
    }
}

/// The guide in the world: a mark over their head while there's something to talk about, and an
/// arrow at the view's edge when they're out of sight.
pub fn draw_guide(ui: &mut Ui, lay: &Layout, world: &bsk_world::World, camera: &crate::view::Camera, g: &GuideState, now: i32) {
    if g.who >= COMPANY_SIZE || g.object_id == 0 {
        return;
    }
    let me = world.player();
    let seen = world.objects.get(&g.object_id).filter(|o| COMPANY == (o.object_type & 0xFFF0));
    let at = seen.map_or((g.x as f64, g.y as f64, me.map_or(0.0, |m| m.z)), |o| (o.x, o.y, o.z));
    // one right beside us needs no arrow, even under the HUD's edge
    if me.is_none_or(|m| (m.x - at.0).hypot(m.y - at.1) > 6.0) {
        hud::edge_arrow(ui, lay, camera, at, COMPANY + g.who as u16, [0x0E4A45, crate::view::COMPANY_COLOR]);
    }
    if !g.news || seen.is_none() {
        return;
    }
    let [px, py] = camera.to_screen(at.0, at.1, at.2);
    let k = camera.scale as f32 / 50.0;
    let bob = ((now as f32 / 260.0).sin() * 2.5) * k;
    let (cx, cy) = (px, py - 58.0 * k + bob);
    let bar = |ui: &mut Ui, grow: f32, rgb: u32| {
        theme::fill(ui.renderer, [cx - 3.0 * k - grow, cy - 11.0 * k - grow, 6.0 * k + 2.0 * grow, 13.0 * k + 2.0 * grow], 2.0 * k, rgb, 1.0);
        theme::fill(ui.renderer, [cx - 3.0 * k - grow, cy + 5.0 * k - grow, 6.0 * k + 2.0 * grow, 6.0 * k + 2.0 * grow], 2.0 * k, rgb, 1.0);
    };
    bar(ui, 2.0 * k, 0x0B2F2C);
    bar(ui, 0.0, crate::view::COMPANY_COLOR);
}

/// The quest log's First Steps tab: every step, those done ticked, the current one lit; and the
/// guide sent away or had back (`guided`; none where the server has none). Returns that button's place.
#[allow(clippy::too_many_arguments)]
pub fn draw_tab(ui: &mut Ui, body: [f32; 4], steps: Steps, guided: Option<bool>, nexus_key: &str, s: f32, mouse: (f64, f64), hover: &mut Option<i32>) -> Option<[f32; 4]> {
    let font = |size: f32| (size * s).round().max(9.0);
    let head = if steps.held { tr("Do them as a guest if you like: register, and every reward is paid at once.") } else { tr("One after another, each paid as it's done, and a pet for the last.") };
    let away = guided.map(|on| {
        let r = [body[0] + body[2] - 170.0 * s, body[1] - 5.0 * s, 170.0 * s, 26.0 * s];
        ui.button(r, if on { tr("I know my way") } else { tr("Bring my guide back") }, if on { Kind::Secondary } else { Kind::Primary }, inside(r, mouse), s * 0.85);
        r
    });
    ui.label_fit(head, body[0], body[1], body[2] - if away.is_some() { 184.0 * s } else { 0.0 }, font(13.0), true, if steps.held { color::ACCENT_HI } else { color::TEXT_DIM });
    let top = body[1] + 26.0 * s;
    let gap = 5.0 * s;
    let n = steps.all.len().max(1) as f32;
    let h = ((body[1] + body[3] - top - gap * (n - 1.0)) / n).min(56.0 * s);
    for (i, step) in steps.all.iter().enumerate() {
        let r = [body[0], top + i as f32 * (h + gap), body[2], h];
        let (done, now) = (i < steps.at, i == steps.at);
        crate::quests::card(ui, r, now, done, 0.0, s);
        let (cx, cy) = (r[0] + 22.0 * s, r[1] + h / 2.0);
        if done {
            crate::quests::check(ui, cx, cy, 8.0 * s, s);
        } else {
            let t = (i + 1).to_string();
            let tw = ui.measure(&t, font(15.0), true);
            ui.label(&t, cx - tw / 2.0, (cy - ui.digit_middle(font(15.0), true)).round(), font(15.0), true, if now { color::GOLD } else { color::TEXT_MUTED });
        }
        let rw = rewards_width(ui, &step.rewards, s * 0.9);
        let rx = r[0] + r[2] - rw - 6.0 * s;
        reward_row(ui, &step.rewards, rx, cy, s * 0.9, mouse, done, hover);
        let tx = r[0] + 44.0 * s;
        let mut room = rx - tx - 14.0 * s;
        if now && step.goal > 1 {
            let count = format!("{} / {}", steps.progress, step.goal);
            let cw = ui.measure(&count, font(13.0), true);
            room -= cw + 14.0 * s;
            ui.label(&count, rx - cw - 14.0 * s, (cy - ui.digit_middle(font(13.0), true)).round(), font(13.0), true, color::GOLD);
        }
        let dim = if done { color::TEXT_MUTED } else { color::TEXT };
        ui.label_fit(&title(step), tx, cy - 17.0 * s, room, font(14.0), true, dim);
        let dim = if done { theme::shade(color::TEXT_MUTED, -0.2) } else { color::TEXT_DIM };
        ui.label_fit(&text(step, nexus_key), tx, cy + 2.0 * s, room, font(11.5), false, dim);
    }
    away
}

#[cfg(test)]
mod tests {
    use super::*;

    fn step(id: &str, goal: i32) -> FirstStepInfo {
        FirstStepInfo { id: id.into(), title: "Server title".into(), text: "Server text".into(), goal, rewards: vec![].into() }
    }

    fn here(map: &str) -> Here<'_> {
        Here { map, level: 20, low: false, guide: None, nexus_key: "" }
    }

    /// Every step and every line the server's data has is known here, with the same English words.
    #[test]
    fn words_match_the_servers() {
        let path = concat!(env!("CARGO_MANIFEST_DIR"), "/../../source/Shared/resources/data/quests.json");
        let json = std::fs::read_to_string(path).unwrap().replace("\r\n", "\n");
        let part = |name: &str| json.split(&format!("\"{name}\": [")).nth(1).unwrap().split("\n  ]").next().unwrap().to_owned();
        let quoted = |l: &str, k: &str| l.split(&format!("\"{k}\": \"")).nth(1).unwrap().split('"').next().unwrap().to_owned();
        let mut n = 0;
        for l in part("newcomer").lines().filter(|l| l.contains("\"id\"")) {
            let goal: i32 = l.split("\"goal\": ").nth(1).unwrap().split(',').next().unwrap().trim().parse().unwrap();
            let st = step(&quoted(l, "id"), goal);
            assert_eq!(title(&st), quoted(l, "title"));
            assert_eq!(text(&st, ""), quoted(l, "text").replace("{n}", &goal.to_string()));
            n += 1;
        }
        assert_eq!(n, 10);
        let mut said = 0;
        for l in part("guideLines").lines().filter(|l| l.contains("\"id\"")) {
            assert_eq!(line(&quoted(l, "id"), 5, "unknown", ""), quoted(l, "text").replace("{n}", "5"));
            said += 1;
        }
        assert_eq!(said, 37);
    }

    #[test]
    fn what_we_dont_know_has_the_servers_words() {
        assert_eq!((title(&step("later", 1)).as_str(), text(&step("later", 1), "R").as_str()), ("Server title", "Server text"));
        assert_eq!(line("later.open", 1, "Server line", "R"), "Server line");
        assert!(button("later", here("Nexus")).is_none());
    }

    /// With a key set for the Nexus, every line names it and none the command.
    #[test]
    fn the_nexus_key_is_named() {
        for t in [text(&step("nexus", 1), "R"), line("nexus.open", 1, "", "R"), line("nexus.nudge", 1, "", "R"), line("warn", 1, "", "R"), line("rescue", 1, "", "R")] {
            assert!(t.contains("ress R") && !t.contains("/nexus"), "{t}");
        }
    }

    #[test]
    fn the_button_goes_where_the_step_is() {
        let act = |id: &str, h: Here| button(id, h).map(|b| b.1);
        assert_eq!(act("gear", here("Nexus")), Some(Act::Say("/gear")));
        assert_eq!(act("gear", here("Realm")), Some(Act::Nexus));
        assert_eq!(act("gods", here("Nexus")), Some(Act::Say("/godlands")));
        assert_eq!(act("level10", here("Nexus")), None);
        assert_eq!(act("elder", here("Nexus")), Some(Act::Say("/guide go")));
        assert_eq!(act("elder", here("Elder Sprite World")), None);
        // about to die in the realm: out of it, whatever the step
        assert_eq!(act("level20", Here { low: true, ..here("Realm 2") }), Some(Act::Nexus));
        assert_eq!(act("level20", Here { low: true, ..here("Nexus") }), Some(Act::Say("/realm")));
        // a new character on the later steps grows up first
        assert_eq!(act("raise", Here { level: 3, ..here("Nexus") }), Some(Act::Say("/realm")));
    }
}
