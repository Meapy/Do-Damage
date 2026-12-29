//! The chat: its lines, channels and what's shown of them.

use super::*;

/// One chat line (`TextBoxLine`)./// One chat line (`TextBoxLine`).
#[derive(Debug, Clone)]
pub struct ChatLine {
    pub name: String,
    pub recipient: String,
    pub text: String,
    pub name_color: i32,
    pub text_color: i32,
    /// The speaker's rank (`TextBoxLine.rankIcon_`), or -1 for none.
    pub stars: i32,
    /// The speaker's title (`Text.title`): `TITLE_GILDED`, or 0 for none.
    pub title: u8,
    /// The speaker's Hard Mode stat (`stars::HardLook::from_stat`), 0 for a plain star.
    pub hard: i32,
    /// When it arrived, ms.
    pub at: i32,
    /// The game's answer to a command we'd just sent (`Game::add_chat`): shown even while the
    /// chat hides `ChatKind::System`, so a command never seems to do nothing.
    pub reply: bool,
}

/// `Text.title`: the speaker holds this season's Gilded Realm Pass.
pub const TITLE_GILDED: u8 = 1;
/// The "[Gilded]" tag's gold. Only the tag is drawn in it, so `draw_chat` knows it by its colour
/// and gives it its glint.
pub const GILDED_TAG: u32 = 0xF2D06B;

/// The Gilded tag: gold letters a soft light runs across every few seconds, left to right, with
/// a small four-point glint where it leaves. Quiet the rest of the time.
fn draw_gilded_tag(ui: &mut Ui, tag: &str, x: f32, y: f32, size: f32, line_h: f32, now: i32) {
    const PERIOD: i32 = 4200;
    const SWEEP: f32 = 900.0;
    let total = ui.measure_rich(tag.trim_end(), size).max(1.0);
    // where the light is along the tag, 0 to 1 (past 1: resting until the next pass)
    let t = (now.rem_euclid(PERIOD)) as f32 / SWEEP;
    let mut cx = x;
    for ch in tag.chars() {
        let s = ch.to_string();
        let w = ui.measure_rich(&s, size);
        let at = (cx + w / 2.0 - x) / total;
        let near = (1.0 - ((at - t * 1.3 + 0.15).abs() / 0.18)).clamp(0.0, 1.0);
        ui.label_rich(&s, cx, y, size, crate::pass::mix(GILDED_TAG, 0xFFF4C8, near * 0.85), now);
        cx += w;
    }
    // the glint as the light leaves the tag's end
    let fade = 1.0 - ((t - 1.0) / 0.25).abs();
    if fade > 0.0 {
        crate::pass::sparkle(ui.renderer, x + total + 1.0, y + line_h * 0.3, size * 0.35 * fade, 0xFFF4C8, 0.9 * fade);
    }
}

impl ChatLine {
    /// `getTextBlock`: the pieces and their colours. `me` is our name (for "To:" lines).
    pub fn pieces(&self, me: &str) -> Vec<(String, u32, bool)> {
        let mut name = self.name.clone();
        let mut name_color = if self.name_color == 0x12_3456 {
            0x00FE00
        } else if self.name_color != 0 {
            self.name_color as u32
        } else {
            0x00FF00
        };
        let mut text_color = if self.text_color != 0 { self.text_color as u32 } else { 0xFFFFFF };
        match self.name.as_str() {
            "" => text_color = 0xFFFF00,
            "&" => text_color = 0xCCBB00,
            "*Client*" => text_color = 0x0000FF,
            "*Help*" => text_color = 0xFF5B05,
            "*Error*" => text_color = 0xFF0000,
            _ => {}
        }
        if matches!(self.name.as_str(), "" | "&" | "*Client*" | "*Help*" | "*Error*") {
            name.clear();
        }
        if let Some(rest) = self.name.strip_prefix('#') {
            name = rest.to_owned();
            name_color = 0xFFA800;
        }
        if let Some(rest) = self.name.strip_prefix('@') {
            name = rest.to_owned();
            (name_color, text_color) = (0xFFFF00, 0xFFFF00);
        }
        let mut out = Vec::new();
        match self.recipient.as_str() {
            "" => {}
            "*Guild*" => (name_color, text_color) = (0xA6FF5D, 0xA6FF5D),
            "*Party*" => (name_color, text_color) = (0x78A0FF, 0x78A0FF),
            "*All*" => (name_color, text_color) = (0xF5C77E, 0xF5C77E),
            // a watcher's line in the Scrying Glass's chat while it shows us
            "*Glass*" => {
                text_color = GLASS_COLOUR;
                out.push((format!("[{}] ", tr("Scrying Glass")), GLASS_COLOUR, false));
            }
            to => {
                (name_color, text_color) = (0x00F0FF, 0x00F0FF);
                if self.name == me {
                    out.push((format!("{} ", tr("To:")), 0x00F0FF, false));
                    name = to.to_owned();
                }
            }
        }
        if !name.is_empty() && self.title == TITLE_GILDED {
            out.push((format!("[{}] ", tr("Gilded")), GILDED_TAG, false));
        }
        if !name.is_empty() {
            out.push((format!("<{name}> "), name_color, false));
        }
        if self.is_help_call() {
            let place = crate::content::object_name(help_call_place(&self.text).unwrap_or(""));
            // the link stands where the language has it
            let line = tf!("is requesting help in {place}. Accept the call or /visit them, or {link}.", place, link = "\n");
            let (before, after) = line.split_once('\n').unwrap_or((&line, ""));
            out.push((before.to_owned(), text_color, false));
            out.push((tr("click here to join and help").to_owned(), color::ACCENT_HI, true));
            out.push((after.to_owned(), text_color, false));
        } else {
            out.push((self.text.clone(), text_color, false));
        }
        out
    }

    fn is_help_call(&self) -> bool {
        !self.name.is_empty() && is_help_text(&self.text)
    }
}

/// The world a call for help names, as the server words it.
fn help_call_place(text: &str) -> Option<&str> {
    text.strip_prefix("is requesting help in ")?
        .strip_suffix(". Accept the call or /visit them, or click here to join and help.")
        .filter(|place| !place.is_empty())
}

pub fn is_help_text(text: &str) -> bool {
    help_call_place(text).is_some()
}

/// A wrapped chat row: the rank star leading it (a line's first row only), its pieces and the
/// player a help link visits.
type ChatRow = (Option<(i32, crate::stars::HardLook)>, Vec<(String, u32, bool)>, Option<String>);

/// Where a line you type goes: this world (`Local`, as plain text always has), every player
/// (`All`), your guild or your party. Picked with the buttons above the chat box, or by typing
/// `/all`, `/local`, `/guild` or `/party` in front of a line.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub enum ChatChannel {
    All,
    #[default]
    Local,
    Guild,
    Party,
}

impl ChatChannel {
    /// The buttons, in order.
    pub const ALL: [ChatChannel; 4] = [ChatChannel::All, ChatChannel::Local, ChatChannel::Guild, ChatChannel::Party];

    /// The command that sends a line to this channel, or `None` for Local (plain text).
    pub fn command(self) -> Option<&'static str> {
        match self {
            ChatChannel::All => Some("/all"),
            ChatChannel::Local => None,
            ChatChannel::Guild => Some("/guild"),
            ChatChannel::Party => Some("/party"),
        }
    }

    /// The line as it is sent: a line that is already a command (`/tell`, `/all`...) goes as it is.
    pub fn send_line(self, line: &str) -> String {
        match self.command() {
            Some(command) if !line.trim_start().starts_with('/') => format!("{command} {line}"),
            _ => line.to_owned(),
        }
    }

    pub(crate) fn label(self) -> &'static str {
        match self {
            ChatChannel::All => tr("All"),
            ChatChannel::Local => tr("Local"),
            ChatChannel::Guild => tr("Guild"),
            ChatChannel::Party => tr("Party"),
        }
    }

    /// The channel's colour: its tab, the chat box while it's picked, and (All, Guild, Party)
    /// its lines in the chat.
    pub fn colour(self) -> u32 {
        match self {
            ChatChannel::All => 0xF5C77E,
            ChatChannel::Local => 0xD9D2EE,
            ChatChannel::Guild => 0xA6FF5D,
            ChatChannel::Party => 0x78A0FF,
        }
    }

    /// A channel by its command's name (`all`, `local`, `guild`, `party`), as `--chat` takes it.
    pub fn of(name: &str) -> Option<ChatChannel> {
        ChatChannel::ALL.into_iter().find(|c| match c.command() {
            Some(command) => command[1..].eq_ignore_ascii_case(name),
            None => name.eq_ignore_ascii_case("local"),
        })
    }
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum ChatClickTarget {
    Player(String),
    Visit(String),
    /// A channel button above the chat box: that channel for the lines typed from now on.
    Channel(ChatChannel),
    /// The menu button at the box's right end: open or close the list of kinds to show.
    ShowMenu,
    /// A row of that list: show or hide that kind of line.
    Show(ChatKind),
    /// The rest of the list (taken, so a click there leaves the chat open).
    ShowList,
}

#[derive(Debug, Clone, PartialEq)]
pub struct ChatClick {
    pub target: ChatClickTarget,
    pub rect: [f32; 4],
}

/// The chat box `r` and its channel tabs, which sit on its top edge like a browser's: the quiet
/// ones behind it, the picked one joined to it, both drawn in the channel's colour. Returns the
/// top of the tabs.
fn draw_chat_tabs(ui: &mut Ui, r: [f32; 4], channel: ChatChannel, mouse: (f32, f32), clicks: &mut Vec<ChatClick>, size: f32, s: f32) -> f32 {
    let accent = channel.colour();
    let radius = 6.0 * s;
    let b = s.max(1.0);
    let tab_size = (size * 0.95).round().max(12.0);
    let pad = 11.0 * s;
    let dot = (tab_size * 0.42).round().max(4.0);
    let tab_h = (tab_size * 1.85).round();
    let lowered = 3.0 * s;
    let top = r[1] - tab_h;
    // each tab's place, the widest label setting none apart from the others
    let mut tabs = Vec::new();
    let mut x = r[0] + 8.0 * s;
    for c in ChatChannel::ALL {
        let w = pad + dot + 7.0 * s + ui.measure(c.label(), tab_size, true) + pad;
        tabs.push((c, [x, top, w, tab_h]));
        x += w + 3.0 * s;
    }
    let under_mouse = |t: [f32; 4]| mouse.0 >= t[0] && mouse.1 >= t[1] && mouse.0 < t[0] + t[2] && mouse.1 < r[1];
    let text_at = |t: [f32; 4], drop: f32| t[1] + drop + (t[3] - drop - tab_size * 1.22) / 2.0;
    let draw_label = |ui: &mut Ui, c: ChatChannel, t: [f32; 4], drop: f32, (dot_alpha, rgb, bold): (f32, u32, bool)| {
        let cy = t[1] + drop + (t[3] - drop) / 2.0;
        theme::fill(ui.renderer, [t[0] + pad, cy - dot / 2.0, dot, dot], dot / 2.0, c.colour(), dot_alpha);
        ui.label(c.label(), t[0] + pad + dot + 7.0 * s, text_at(t, drop), tab_size, bold, rgb);
    };
    // the quiet tabs, a little lower, their feet hidden behind the box
    for &(c, t) in tabs.iter().filter(|(c, _)| *c != channel) {
        let hover = under_mouse(t);
        let body = [t[0], t[1] + lowered, t[2], t[3] - lowered + radius];
        let (top_rgb, bottom_rgb) = if hover { (theme::shade(color::PANEL_TOP, 0.08), color::PANEL_TOP) } else { (color::PANEL_TOP, color::PANEL_BOTTOM) };
        theme::frame(ui.renderer, body, radius, b, (if hover { color::BORDER_HI } else { color::BORDER }, 0.95), ((top_rgb, 0.9), (bottom_rgb, 0.92)));
        // bright and bold even while quiet, so every channel reads at a glance
        let text = if hover { 0xFFFFFF } else { color::TEXT };
        draw_label(ui, c, t, lowered, (1.0, text, true));
        clicks.push(ChatClick { target: ChatClickTarget::Channel(c), rect: [t[0], t[1], t[2], r[1] - t[1]] });
    }
    // the box, its edge and a soft glow in the channel's colour
    theme::fill(ui.renderer, [r[0] - 3.0 * s, r[1] - 3.0 * s, r[2] + 6.0 * s, r[3] + 6.0 * s], radius + 3.0 * s, accent, 0.16);
    // (one flat, opaque colour with the picked tab, so where they overlap they read as one piece)
    let inside = theme::shade(color::FIELD, 0.03);
    theme::frame(ui.renderer, r, radius, b, (accent, 0.9), ((inside, 1.0), (inside, 1.0)));
    // the picked tab, joined to the box: its frame open at the foot, over the box's edge
    if let Some(&(c, t)) = tabs.iter().find(|(c, _)| *c == channel) {
        theme::fill(ui.renderer, [t[0] - 3.0 * s, t[1] - 3.0 * s, t[2] + 6.0 * s, t[3] + 3.0 * s], radius + 3.0 * s, accent, 0.16);
        theme::frame(ui.renderer, [t[0], t[1], t[2], t[3] + radius], radius, b, (accent, 0.9), ((inside, 1.0), (inside, 1.0)));
        theme::fill(ui.renderer, [t[0] + b, r[1] - b, t[2] - 2.0 * b, radius + 2.0 * b], 0.0, inside, 1.0);
        // a bright line along the top, as the box's own highlight
        theme::fill(ui.renderer, [t[0] + radius, t[1] + b, t[2] - 2.0 * radius, b], 0.0, accent, 0.45);
        draw_label(ui, c, t, 0.0, (1.0, accent, true));
        clicks.push(ChatClick { target: ChatClickTarget::Channel(c), rect: [t[0], t[1], t[2], r[1] - t[1]] });
    }
    top
}

/// The colour of what the Scrying Glass's watchers say to the player it shows.
pub const GLASS_COLOUR: u32 = 0xB8A4FF;

/// Which channel a line of the chat came by: `*All*`, `*Guild*` and `*Party*` theirs, the rest
/// (plain lines, whispers, the server's own, the Scrying Glass's) Local.
pub fn channel_of(line: &ChatLine) -> ChatChannel {
    match line.recipient.as_str() {
        "*All*" => ChatChannel::All,
        "*Guild*" => ChatChannel::Guild,
        "*Party*" => ChatChannel::Party,
        _ => ChatChannel::Local,
    }
}

/// What a chat line is, for the list the box's menu button opens: a channel's (as `channel_of`
/// has it), a whisper, or the game's own (`System`: the server's notices, NPCs and bosses, the
/// Support Bot, help and errors). Each is a bit of `Settings::chat_hidden`, so all show to begin
/// with, and a kind added later shows until it's unticked.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ChatKind {
    All,
    Local,
    Guild,
    Party,
    Whispers,
    System,
}

impl ChatKind {
    /// The list's rows, in order.
    pub const ALL: [ChatKind; 6] = [ChatKind::All, ChatKind::Local, ChatKind::Guild, ChatKind::Party, ChatKind::Whispers, ChatKind::System];
    /// Every kind's bit.
    pub const EVERY: u8 = 0b11_1111;

    pub fn bit(self) -> u8 {
        1 << self as u8
    }

    pub(super) fn label(self) -> &'static str {
        match self {
            ChatKind::All => tr("All"),
            ChatKind::Local => tr("Local"),
            ChatKind::Guild => tr("Guild"),
            ChatKind::Party => tr("Party"),
            ChatKind::Whispers => tr("Whispers"),
            ChatKind::System => tr("System"),
        }
    }

    /// The colour its lines are drawn in, which fills its box in the list while it's shown.
    fn colour(self) -> u32 {
        match self {
            ChatKind::All => ChatChannel::All.colour(),
            ChatKind::Local => ChatChannel::Local.colour(),
            ChatKind::Guild => ChatChannel::Guild.colour(),
            ChatKind::Party => ChatChannel::Party.colour(),
            ChatKind::Whispers => 0x00F0FF,
            // the server's own yellow
            ChatKind::System => 0xFFFF00,
        }
    }
}

/// Whether a line by `name` is the game's own rather than a player's: the server's notices (""
/// and "&"), the client's, help and errors, and what NPCs and bosses say ("#Name", "@Name").
pub fn is_system(name: &str) -> bool {
    matches!(name, "" | "&" | "*Client*" | "*Help*" | "*Error*") || name.starts_with('#') || name.starts_with('@')
}

/// What kind of line it is: its channel's; a whisper (to us or from us, its recipient a
/// player's name); or `System` for the game's own lines in Local.
pub fn kind_of(line: &ChatLine) -> ChatKind {
    match channel_of(line) {
        ChatChannel::All => ChatKind::All,
        ChatChannel::Guild => ChatKind::Guild,
        ChatChannel::Party => ChatKind::Party,
        ChatChannel::Local if !line.recipient.is_empty() && !line.recipient.starts_with('*') => ChatKind::Whispers,
        ChatChannel::Local if is_system(&line.name) => ChatKind::System,
        ChatChannel::Local => ChatKind::Local,
    }
}

/// Whether the chat shows `line` while the kinds in `hidden` are unticked.
pub fn chat_shows(line: &ChatLine, hidden: u8) -> bool {
    line.reply || hidden & kind_of(line).bit() == 0
}

/// The menu button (three bars) at the right end of the chat box `r`, opening the list of kinds
/// to show; its bars orange while some are hidden. Returns where it is.
fn draw_show_button(ui: &mut Ui, r: [f32; 4], (hidden, open): (u8, bool), mouse: (f32, f32), clicks: &mut Vec<ChatClick>, s: f32) -> [f32; 4] {
    let side = r[3] - 8.0 * s;
    let b = [r[0] + r[2] - side - 4.0 * s, r[1] + 4.0 * s, side, side];
    let hover = inside(b, (mouse.0 as f64, mouse.1 as f64));
    let filtered = hidden & ChatKind::EVERY != 0;
    let edge = if open || hover { color::BORDER_HI } else { color::BORDER };
    let (top, bottom) = if hover || open { (theme::shade(color::PANEL_TOP, 0.08), color::PANEL_TOP) } else { (color::PANEL_TOP, color::PANEL_BOTTOM) };
    theme::frame(ui.renderer, b, 5.0 * s, s.max(1.0), (edge, 0.95), ((top, 1.0), (bottom, 1.0)));
    let rgb = if filtered { color::ACCENT_HI } else if hover || open { color::TEXT } else { color::TEXT_DIM };
    let bar_w = (side * 0.52).round();
    let bar_h = (side * 0.1).round().max(2.0);
    let gap = (side * 0.18).round().max(3.0);
    let x = (b[0] + (side - bar_w) / 2.0).round();
    let y0 = (b[1] + side / 2.0 - bar_h / 2.0 - gap).round();
    for i in 0..3 {
        theme::fill(ui.renderer, [x, y0 + i as f32 * gap, bar_w, bar_h], bar_h / 2.0, rgb, 1.0);
    }
    clicks.push(ChatClick { target: ChatClickTarget::ShowMenu, rect: b });
    b
}

/// The list the menu button opens, above it: "Show in chat", then a row for each kind, its box
/// filled with the kind's colour while it's shown. Its clicks go first, before the chat's names
/// it covers.
fn draw_show_menu(ui: &mut Ui, button: [f32; 4], hidden: u8, mouse: (f32, f32), clicks: &mut Vec<ChatClick>, size: f32, s: f32) {
    let text_size = size.round().max(13.0);
    let title_size = (text_size * 0.85).round().max(11.0);
    let rh = (text_size * 2.0).round();
    let tick = (text_size * 1.15).round();
    let pad = 10.0 * s;
    let title = tr("Show in chat");
    let title_w = ui.measure(title, title_size, true) - tick - 10.0 * s;
    let widest = ChatKind::ALL.iter().map(|k| ui.measure(k.label(), text_size, true)).fold(title_w, f32::max);
    let w = pad + tick + 10.0 * s + widest + pad + 6.0 * s;
    let head = (title_size * 2.0).round();
    let h = head + rh * ChatKind::ALL.len() as f32 + 6.0 * s;
    let list = [button[0] + button[2] - w, button[1] - 6.0 * s - h, w, h];
    theme::frame(ui.renderer, list, 7.0 * s, s.max(1.0), (color::BORDER_HI, 1.0), ((color::PANEL_TOP, 1.0), (color::PANEL_BOTTOM, 1.0)));
    ui.label(title, list[0] + pad, list[1] + (head - title_size * 1.22) / 2.0 + 1.0 * s, title_size, true, color::TEXT_DIM);
    ui.rect(list[0] + pad, list[1] + head - 1.0, list[2] - 2.0 * pad, s.max(1.0), color::BORDER_HI, 1.0);
    let mut rows = Vec::new();
    for (i, kind) in ChatKind::ALL.into_iter().enumerate() {
        let row = [list[0] + 4.0 * s, list[1] + head + 2.0 * s + i as f32 * rh, list[2] - 8.0 * s, rh];
        let hover = inside(row, (mouse.0 as f64, mouse.1 as f64));
        if hover {
            theme::fill(ui.renderer, row, 5.0 * s, 0xFFFFFF, 0.07);
        }
        let on = hidden & kind.bit() == 0;
        let t = [(row[0] + pad - 4.0 * s).round(), (row[1] + (rh - tick) / 2.0).round(), tick, tick];
        tick_box(ui, t, on, kind.colour(), hover, s);
        let rgb = if on || hover { color::TEXT } else { color::TEXT_DIM };
        ui.label(kind.label(), t[0] + tick + 10.0 * s, row[1] + (rh - text_size * 1.22) / 2.0, text_size, true, rgb);
        rows.push(ChatClick { target: ChatClickTarget::Show(kind), rect: row });
    }
    rows.push(ChatClick { target: ChatClickTarget::ShowList, rect: list });
    clicks.splice(0..0, rows);
}

/// How long a chat line stays up while the input is closed, ms.
const CHAT_SHOW_MS: i32 = 30_000;

/// The chat box at the bottom left of the view: the newest lines (all of them, `scroll` rows
/// back, after Page Up), wrapped to fit, and the line being typed, `chat_size` times its usual
/// text, width and height (Options, Visuals), on a glass `chat_alpha` times its usual darkness.
/// The kinds of line in `hidden` (`ChatKind` bits) are left out; while typing, the menu button
/// at the box's right end picks them, its list open while `menu`. Returns clickable player
/// names, help links, the channel tabs and the menu button and list.
#[allow(clippy::too_many_arguments)]
pub fn draw_chat(
    ui: &mut Ui,
    lay: &Layout,
    lines: &[ChatLine],
    me: &str,
    input: Option<&crate::textedit::LineEdit>,
    channel: ChatChannel,
    (hidden, menu): (u8, bool),
    mouse: (f32, f32),
    scroll: Option<usize>,
    chat_size: f32,
    chat_alpha: f32,
    now: i32,
) -> Vec<ChatClick> {
    let mut clicks = Vec::new();
    let s = lay.s;
    let size = lay.font(14.0 * chat_size);
    let line_h = (size * 1.3).round();
    let margin = 10.0 * s;
    let left = lay.left() + margin;
    let max_w = (lay.chat_right() - lay.left() - 2.0 * margin - 16.0 * s).min(620.0 * s * chat_size).max(120.0);
    let mut max_rows = ((lay.h * (0.4 * chat_size).min(0.6)) / line_h).floor().max(3.0) as usize;
    // On a phone, lines that come in while playing keep to a short strip, off the move stick's
    // way; typing or scrolling back shows the whole box.
    let peek = lay.compact && input.is_none() && scroll.is_none();
    let max_w = if peek {
        max_rows = max_rows.min(4);
        max_w.min(((lay.chat_right() - lay.left()) * 0.5).max(120.0))
    } else {
        max_w
    };
    let mut bottom = lay.bottom() - margin;
    let mut button = None;
    if let Some(input) = input {
        let r = [left, bottom - line_h - 12.0 * s, max_w + 16.0 * s, line_h + 12.0 * s];
        bottom = draw_chat_tabs(ui, r, channel, mouse, &mut clicks, size, s) - 6.0 * s;
        let b = draw_show_button(ui, r, (hidden, menu), mouse, &mut clicks, s);
        draw_line_edit(ui, input, [r[0] + 10.0 * s, r[1], b[0] - r[0] - 18.0 * s, r[3]], size, tr("Say something, or /help"), now);
        crate::textedit::boxes::shown([r[0], r[1], b[0] - r[0], r[3]], &input.text, false, true);
        button = Some(b);
    }
    let lines: Vec<&ChatLine> = lines.iter().filter(|l| chat_shows(l, hidden)).collect();
    // Wrap the newest lines into rows, newest at the bottom. A speaker's rank star leads the
    // line's first row.
    let classes = crate::stars::class_count(ui.data);
    let star_k = size / 15.0;
    let star_w = 19.0 * star_k;
    let mut rows: Vec<ChatRow> = Vec::new();
    // the rows above those wrapped, a row a line at least: for the scroll bar
    let mut unwrapped = 0;
    for (n, line) in lines.iter().rev().enumerate() {
        if input.is_none() && scroll.is_none() && now - line.at > CHAT_SHOW_MS {
            break;
        }
        let star = (line.stars >= 0).then_some((line.stars, crate::stars::HardLook::from_stat(line.hard, classes)));
        let wrapped = wrap(ui, &line.pieces(me), size, max_w, if star.is_some() { star_w } else { 0.0 });
        let help_target = line.is_help_call().then(|| line.name.clone());
        for (i, row) in wrapped.into_iter().enumerate().rev() {
            rows.push((
                if i == 0 { star } else { None },
                row,
                help_target.clone(),
            ));
        }
        if rows.len() >= max_rows + scroll.unwrap_or(0) {
            unwrapped = lines.len() - n - 1;
            break;
        }
    }
    let total = rows.len() + unwrapped;
    let skip = scroll.unwrap_or(0).min(rows.len().saturating_sub(max_rows.min(rows.len())));
    rows.drain(..skip);
    rows.truncate(max_rows);
    if rows.is_empty() {
        if let Some(b) = button.filter(|_| menu) {
            draw_show_menu(ui, b, hidden, mouse, &mut clicks, size, s);
        }
        return clicks;
    }
    // A dark glass behind the lines, so they read over any ground.
    let widest = rows
        .iter()
        .map(|(star, row, _)| {
            row.iter()
                .map(|(p, _, _)| ui.measure_rich(p, size))
                .sum::<f32>()
                + if star.is_some() { star_w } else { 0.0 }
        })
        .fold(0.0, f32::max);
    let back_h = rows.len() as f32 * line_h + 10.0 * s;
    let strong = input.is_some() || scroll.is_some();
    // while typing or scrolled back, the scroll bar on the left (when there's more than fits) and
    // the box at its full width, so it keeps its place and size from page to page
    let bar = strong && total > rows.len();
    let bar_w = if bar { 10.0 * s } else { 0.0 };
    let back_w = if strong { max_w + 16.0 * s + bar_w } else { widest + 16.0 * s };
    // as dark as Options, Visuals, Chat background says (none at 0%)
    let back_alpha = if strong { 0.55 } else { 0.32 } * chat_alpha.clamp(0.0, 1.0);
    if back_alpha > 0.0 {
        theme::fill(ui.renderer, [left, bottom - back_h, back_w, back_h], 6.0 * s, 0x000000, back_alpha);
    }
    if skip > 0 {
        let t = tn!(skip, "{n} newer line below (Page Down)|{n} newer lines below (Page Down)");
        let small = lay.font(11.0);
        ui.label(&t, left + 8.0 * s, bottom - back_h - small * 1.4, small, true, color::TEXT_DIM);
    }
    // the scroll bar: where the rows shown are in all of it (Page Up and Down, or the wheel, move it)
    if bar {
        let track = [left + 5.0 * s, bottom - back_h + 5.0 * s, 4.0 * s, back_h - 10.0 * s];
        theme::fill(ui.renderer, track, 2.0 * s, 0x000000, 0.55);
        let h = (track[3] * rows.len() as f32 / total as f32).max(10.0 * s);
        let from_bottom = (track[3] - h) * (skip as f32 / (total - rows.len()).max(1) as f32).min(1.0);
        theme::fill(ui.renderer, [track[0], track[1] + track[3] - h - from_bottom, track[2], h], 2.0 * s, color::ACCENT, 0.9);
    }
    for (i, (star, row, help_target)) in rows.iter().enumerate() {
        let y = bottom - 5.0 * s - line_h * (i as f32 + 1.0);
        let mut x = left + 8.0 * s + bar_w;
        if let Some((stars, hard)) = *star {
            crate::stars::icon_hard(ui.renderer, x + 8.0 * star_k, y + line_h / 2.0, star_k, crate::stars::color(stars, classes), hard);
            x += star_w;
        }
        for (piece, c, help_link) in row {
            let w = ui.measure_rich(piece, size);
            // A player's name ("<Name> "; not NPCs' or announcements'): clickable.
            if let Some(name) = piece.strip_prefix('<').and_then(|p| p.strip_suffix("> ")) {
                if !matches!(*c, 0xFFA800 | 0xFFFF00) && !name.is_empty() && name != me {
                    clicks.push(ChatClick {
                        target: ChatClickTarget::Player(name.to_owned()),
                        rect: [x, y, w, line_h],
                    });
                }
            }
            let shown_color = if *help_link { color::ACCENT_HI } else { *c };
            if *c == GILDED_TAG && !*help_link {
                draw_gilded_tag(ui, piece, x, y, size, line_h, now);
            } else {
                ui.label_rich(piece, x, y, size, shown_color, now);
            }
            if *help_link {
                ui.rect(x, y + line_h - 1.0, w, 1.0, color::ACCENT_HI, 1.0);
                if let Some(target) = help_target {
                    clicks.push(ChatClick {
                        target: ChatClickTarget::Visit(target.clone()),
                        rect: [x, y, w, line_h],
                    });
                }
            }
            x += w;
        }
    }
    // the list last, over the lines it covers
    if let Some(b) = button.filter(|_| menu) {
        draw_show_menu(ui, b, hidden, mouse, &mut clicks, size, s);
    }
    clicks
}
