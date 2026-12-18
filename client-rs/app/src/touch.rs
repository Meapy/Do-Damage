//! Playing by touch: phones and tablets in the browser (and `--touch` tests on the desktop).
//!
//! Every finger is given an owner when it lands, kept until it lifts:
//! - **the interface**: the finger is the mouse. A tap clicks where it landed, a finger held
//!   still for a moment presses (so items drag and tooltips show), and where a list can scroll a
//!   finger dragged up or down scrolls it instead (`Role::Pending` decides which).
//! - **the move stick**: anywhere low in the left part of the world. It appears under the thumb,
//!   and its base follows a thumb that runs past its edge.
//! - **aiming**: the right part of the world. As a stick (the default), the shots go the way it's
//!   pushed; or, `Settings::aim_stick` off, they go where the finger is.
//! - **a button**: the ability (tap to use it ahead; drag from it to place it, lift to cast),
//!   the potions, autofire, the way to the Nexus and the top row (menu, chat, ping, fullscreen).
//! - **the minimap**: dragged sideways it turns the camera; tapped twice, it turns it back.
//! - **a ping**: after the ping button, the next finger is the middle mouse button: a tap pings
//!   what's under it, held it opens the ping wheel (`pings.rs`).
//!
//! While a window is open and taller than the screen (`hud::page`), a finger dragged up or down
//! scrolls the window first, then the list under it.
//!
//! Sizes are in CSS pixels times `px` (the renderer's pixels per CSS pixel), so the controls are
//! as big under a finger on any screen. Nothing here draws or acts unless touch play is on
//! (`App::touch_on`): desktop players never see it.

use crate::hud::Ui;
use crate::theme::{self, color};
use bsk_render::Tint;

/// How far a finger may wander (CSS pixels) and still be a tap.
const SLOP: f64 = 10.0;
/// A finger held this long without moving presses (drags an item, shows a tooltip).
const HOLD_MS: i32 = 170;
/// The move and aim sticks: the base's radius, and the knob's.
const STICK_R: f32 = 58.0;
const KNOB_R: f32 = 25.0;
/// Inside this share of the stick's radius it's at rest.
const DEAD: f64 = 0.22;
/// The ability button's radius, the small buttons', and the top row's.
const ABILITY_R: f32 = 40.0;
const SMALL_R: f32 = 25.0;
const NEXUS_R: f32 = 28.0;
const TOP_R: f32 = 19.0;
/// Dragging from the ability button this far (CSS pixels) reaches `REACH_TILES` away.
const ABILITY_DRAG: f64 = 90.0;
pub const REACH_TILES: f64 = 7.5;
/// Aim assist (`Settings::aim_assist`): an enemy this close to the aim (radians), within this
/// many tiles, takes the shots.
pub const ASSIST_CONE: f64 = 0.33;
pub const ASSIST_RANGE: f64 = 13.0;
/// The share of the world's width the move stick's side takes, and the top of the world kept
/// for its lists (the quest, the realm's events), where a finger is the mouse.
const STICK_SIDE: f32 = 0.45;
const TOP_KEPT: f32 = 0.28;

/// What a button does.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Control {
    Ability,
    Health,
    Magic,
    Autofire,
    /// Back to the Nexus: big, as it's pressed in a hurry.
    Nexus,
    Menu,
    Chat,
    Ping,
    Fullscreen,
}

#[derive(Clone, Copy, Debug, PartialEq)]
enum Role {
    /// The interface's finger, before it's a tap, a press or a scroll.
    Pending,
    /// The interface's finger, pressing as the mouse's button.
    Press,
    /// The interface's finger, scrolling a list: the lines not yet scrolled.
    Scroll(f64),
    Stick,
    Aim,
    Button(Control),
    /// On the minimap: a tap there clicks; dragged sideways (true), it turns the camera.
    Turn(bool),
    /// After the ping button: the middle mouse button.
    Ping,
    /// A second finger for the interface, or one on the portrait screen: nothing.
    Ignored,
}

#[derive(Clone, Copy, Debug)]
struct Finger {
    id: u64,
    role: Role,
    /// Where it landed (the stick's base, which follows the finger), and where it is.
    start: (f64, f64),
    pos: (f64, f64),
    at: i32,
    /// It has gone further than a tap may.
    moved: bool,
    /// Where it was across at the last move (turning the camera by the minimap).
    last_x: f64,
}

impl Finger {
    fn new(id: u64, role: Role, start: (f64, f64), pos: (f64, f64), at: i32) -> Self {
        Finger { id, role, start, pos, at, moved: false, last_x: pos.0 }
    }

    /// Where the finger was across before this move.
    fn pos_before_turn(&self) -> f64 {
        self.last_x
    }
}

/// A finger's change, as winit gives it.
#[derive(Clone, Copy, Debug, PartialEq)]
pub enum Phase {
    Down,
    Move,
    Up,
    Cancel,
}

/// What the frame knows that decides a finger's owner.
#[derive(Clone, Copy, Debug)]
pub struct Ctx {
    /// The controls are up: in a world, nothing open over it.
    pub controls: bool,
    /// Something open scrolls (a window's list, a screen), so a drag up or down scrolls.
    pub scrollable: bool,
    /// The renderer's height, and the right edge of the world (the HUD's bar is beyond it).
    pub h: f32,
    pub view_w: f32,
    /// Renderer pixels a CSS pixel.
    pub px: f32,
    /// Left-handed: the stick on the right, aiming and the buttons on the left.
    pub left_handed: bool,
    /// Aim as a stick (else at the finger).
    pub aim_stick: bool,
    pub fullscreen: bool,
    /// How big the controls are drawn (1 as designed).
    pub size: f32,
    /// The minimap, where a finger turns the camera.
    pub minimap: Option<[f32; 4]>,
    /// Where the minimap ends, its zoom buttons under it included.
    pub minimap_end: f32,
    /// The character card open over the world beside the bar: the buttons keep clear of it.
    pub card: Option<[f32; 4]>,
    /// The screen's edges kept clear (`hud::Layout::safe`): the buttons keep inside them.
    pub safe: [f32; 4],
    /// There's a way to the Nexus: the button shows (not in the Nexus itself).
    pub nexus: bool,
}

impl Ctx {
    /// The renderer's pixels for `css` CSS pixels at the player's size.
    fn d(&self, css: f32) -> f32 {
        css * self.px * self.size
    }
}

/// What the fingers did this frame, for the game.
#[derive(Debug, Default)]
pub struct Out {
    /// The mouse moved here.
    pub mouse: Option<(f64, f64)>,
    /// Left button presses (true) and releases, and where.
    pub clicks: Vec<(bool, (f64, f64))>,
    /// Lines to scroll (up positive, as the mouse wheel).
    pub wheel: f32,
    /// How far a scrolling finger moved down, in renderer pixels (a window taller than the screen
    /// scrolls with it before its list does).
    pub drag_y: f64,
    /// The camera's turn (radians), and whether it goes back to the start.
    pub turn: f64,
    pub turn_reset: bool,
    /// The middle button's presses (true) and releases, and where (pings).
    pub ping: Vec<(bool, (f64, f64))>,
    /// Buttons pressed (true) or let go.
    pub controls: Vec<(Control, bool)>,
}

#[derive(Debug, Default)]
pub struct Touch {
    /// Touch play is on (the controls show, the phone layout): `App::touch_on` sets it.
    pub on: bool,
    /// A finger has touched the screen since the mouse last moved (`Settings::touch_mode` Auto).
    pub seen: bool,
    fingers: Vec<Finger>,
    events: Vec<(u64, Phase, (f64, f64))>,
    /// The aim's last direction on the screen (radians), kept for autofire and the ability.
    pub last_aim: Option<f64>,
    /// Where autofire aims itself this frame (screen radians): the nearest enemy in range, while
    /// the aim isn't held. `None`: no enemy, so it keeps `last_aim`.
    pub auto_aim: Option<f64>,
    /// Where the player stands on the screen, and pixels a tile (the frame's camera).
    pub player: (f64, f64),
    pub tile_px: f64,
    /// The ability's target, on the screen, as the finger let go (`None`: a tap, aimed ahead).
    pub ability_target: Option<Option<(f64, f64)>>,
    /// The HUD's boxes last drawn, where a finger is always the interface's.
    pub hud: Vec<[f32; 4]>,
    /// The buttons last drawn.
    buttons: Vec<(Control, [f32; 4])>,
    /// The frame's context, kept for drawing.
    ctx: Option<Ctx>,
    /// The mouse goes off the screen next frame: a lifted finger leaves no hover behind.
    park: bool,
    /// The aim finger's start counts its own deadzone only once it has moved.
    pub firing: bool,
    /// The ping button was tapped: the next finger pings.
    pub ping_armed: bool,
    /// When the minimap was last tapped (a second tap soon after turns the camera back).
    mini_tap: Option<i32>,
}

fn dist(a: (f64, f64), b: (f64, f64)) -> f64 {
    (a.0 - b.0).hypot(a.1 - b.1)
}

fn inside(r: [f32; 4], (x, y): (f64, f64)) -> bool {
    let (x, y) = (x as f32, y as f32);
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

/// A circle's box round (cx, cy).
fn circle(cx: f32, cy: f32, r: f32) -> [f32; 4] {
    [cx - r, cy - r, 2.0 * r, 2.0 * r]
}

/// Whether a point is in a circle's box, a little generous (fingers are blunt).
fn on_circle(r: [f32; 4], pos: (f64, f64)) -> bool {
    let (cx, cy, rad) = (r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, r[2] / 2.0);
    dist(pos, (cx as f64, cy as f64)) <= rad as f64 * 1.18
}

impl Touch {
    /// Touch play to begin with: `seen` as if the screen had been touched (a phone, `--touch`).
    pub fn new(seen: bool) -> Self {
        Touch { seen, ..Default::default() }
    }

    /// A finger's change, kept for the frame.
    pub fn event(&mut self, id: u64, phase: Phase, pos: (f64, f64)) {
        self.events.push((id, phase, pos));
    }

    /// Whether any finger is down.
    pub fn busy(&self) -> bool {
        !self.fingers.is_empty()
    }

    /// A finger is turning the camera on the minimap.
    pub fn turning(&self) -> bool {
        self.fingers.iter().any(|f| f.role == Role::Turn(true))
    }

    /// Where the buttons go, for this frame's size and hand.
    pub fn layout(ctx: &Ctx) -> Vec<(Control, [f32; 4])> {
        let d = |v: f32| ctx.d(v);
        let margin = d(16.0);
        // the ability in the corner of the world by the HUD's bar, the potions and autofire
        // round it on the screen's side
        let left = ctx.safe[0];
        let flip = |x: f32| if ctx.left_handed { left + ctx.view_w - x } else { x };
        // the world's right edge, or the open card's left (left-handed, they're across from it)
        let right = ctx.card.map_or(ctx.view_w, |r| r[0]);
        let corner = if ctx.left_handed { ctx.view_w } else { right };
        let (ax, ay) = (corner - margin - d(ABILITY_R) - d(8.0), ctx.h - ctx.safe[3] - margin - d(ABILITY_R) - d(10.0));
        let ring = d(ABILITY_R + SMALL_R + 10.0);
        let around = |deg: f32| {
            let a = deg.to_radians();
            (ax + ring * a.cos(), ay - ring * a.sin())
        };
        let (hx, hy) = around(180.0);
        let (mx, my) = around(132.0);
        let (fx, fy) = around(88.0);
        let mut out = vec![
            (Control::Ability, circle(flip(ax), ay, d(ABILITY_R))),
            (Control::Health, circle(flip(hx), hy, d(SMALL_R))),
            (Control::Magic, circle(flip(mx), my, d(SMALL_R))),
            (Control::Autofire, circle(flip(fx), fy, d(SMALL_R * 0.86))),
        ];
        // where the top row ends at the latest
        let mut row_end = right - margin;
        // the way to the Nexus over autofire, by the bar: in the thumb's reach, but off where it
        // aims. Beside the minimap where there's no room under it.
        if ctx.nexus {
            let r = d(NEXUS_R);
            let mut x = corner - margin - r;
            let y = (fy - d(SMALL_R * 0.86 + 12.0) - r).max(ctx.safe[1] + d(4.0) + r);
            if let Some(m) = ctx.minimap.filter(|_| !ctx.left_handed && y - r < ctx.minimap_end + d(4.0)) {
                x = x.min(m[0] - d(10.0) - r);
                row_end = row_end.min(x - r - d(8.0));
            }
            out.push((Control::Nexus, circle(flip(x), y, r)));
        }
        // the top row, in the middle of the world's top edge (or as far left as the card needs)
        let mut top = vec![Control::Menu, Control::Chat, Control::Ping];
        if ctx.fullscreen {
            top.push(Control::Fullscreen);
        }
        let gap = d(10.0);
        let r = d(TOP_R);
        let width = top.len() as f32 * 2.0 * r + (top.len() - 1) as f32 * gap;
        let mut x = ((left + ctx.view_w - width) / 2.0).min(row_end - width) + r;
        for c in top {
            out.push((c, circle(x, ctx.safe[1] + d(8.0) + r, r)));
            x += 2.0 * r + gap;
        }
        out
    }

    /// Who owns a finger landing at `pos`.
    fn owner(&self, ctx: &Ctx, pos: (f64, f64)) -> Role {
        let has = |r: Role| self.fingers.iter().any(|f| f.role == r);
        let ui = || if has(Role::Pending) || has(Role::Press) || self.fingers.iter().any(|f| matches!(f.role, Role::Scroll(_))) { Role::Ignored } else { Role::Pending };
        if !ctx.controls {
            return ui();
        }
        if let Some((c, _)) = self.buttons.iter().find(|(_, r)| on_circle(*r, pos)) {
            return Role::Button(*c);
        }
        if self.ping_armed {
            return Role::Ping;
        }
        if ctx.minimap.is_some_and(|r| inside(r, pos)) && !has(Role::Turn(false)) && !has(Role::Turn(true)) {
            return Role::Turn(false);
        }
        if self.hud.iter().any(|r| inside(*r, pos)) || pos.0 as f32 >= ctx.view_w {
            return ui();
        }
        let x = pos.0 as f32 / ctx.view_w;
        let stick_side = if ctx.left_handed { x > 1.0 - STICK_SIDE } else { x < STICK_SIDE };
        if stick_side {
            // the top of that side is the lists'
            if (pos.1 as f32) < ctx.h * TOP_KEPT {
                return ui();
            }
            return if has(Role::Stick) { Role::Ignored } else { Role::Stick };
        }
        if has(Role::Aim) {
            Role::Ignored
        } else {
            Role::Aim
        }
    }

    /// Take the frame's finger changes and the time passing: what the game should do.
    pub fn update(&mut self, now: i32, ctx: Ctx) -> Out {
        let mut out = Out::default();
        if self.park {
            self.park = false;
            if self.fingers.iter().all(|f| matches!(f.role, Role::Stick | Role::Aim | Role::Button(_) | Role::Ignored)) {
                out.mouse = Some((-10_000.0, -10_000.0));
            }
        }
        self.buttons = Self::layout(&ctx);
        self.ctx = Some(ctx);
        let slop = SLOP * ctx.px as f64;
        for (id, phase, pos) in std::mem::take(&mut self.events) {
            match phase {
                Phase::Down => {
                    // a finger already down under this id (a lost lift): forget it
                    self.fingers.retain(|f| f.id != id);
                    let role = self.owner(&ctx, pos);
                    let mut start = pos;
                    match role {
                        Role::Pending => {
                            out.mouse = Some(pos);
                            if !ctx.scrollable {
                                out.clicks.push((true, pos));
                                self.fingers.push(Finger::new(id, Role::Press, start, pos, now));
                                continue;
                            }
                        }
                        Role::Stick => {
                            // the base kept whole on the screen
                            let r = ctx.d(STICK_R) as f64;
                            start = (pos.0.clamp(r, ctx.view_w as f64 - r), pos.1.clamp(r, ctx.h as f64 - r));
                        }
                        Role::Aim | Role::Turn(_) => {}
                        Role::Ping => {
                            out.ping.push((true, pos));
                            out.mouse = Some(pos);
                        }
                        Role::Button(c) => {
                            // the potions drink at once; the others act as the finger lifts
                            if matches!(c, Control::Health | Control::Magic) {
                                out.controls.push((c, true));
                                out.controls.push((c, false));
                            }
                        }
                        _ => {}
                    }
                    self.fingers.push(Finger::new(id, role, start, pos, now));
                }
                Phase::Move => {
                    let Some(f) = self.fingers.iter_mut().find(|f| f.id == id) else { continue };
                    f.pos = pos;
                    if dist(f.start, pos) > slop {
                        f.moved = true;
                    }
                    match f.role {
                        Role::Pending if f.moved => {
                            let (dx, dy) = (pos.0 - f.start.0, pos.1 - f.start.1);
                            if dy.abs() > dx.abs() {
                                f.role = Role::Scroll(0.0);
                                f.start = pos;
                            } else {
                                f.role = Role::Press;
                                out.clicks.push((true, f.start));
                                out.mouse = Some(pos);
                            }
                        }
                        Role::Press | Role::Ping => out.mouse = Some(pos),
                        Role::Turn(_) => {
                            // a minimap's width across is a quarter turn
                            let dx = pos.0 - f.pos_before_turn();
                            if f.moved {
                                f.role = Role::Turn(true);
                            }
                            if let (Role::Turn(true), Some(r)) = (f.role, ctx.minimap) {
                                out.turn += dx / (r[2].max(1.0) as f64) * std::f64::consts::FRAC_PI_2;
                            }
                            f.last_x = pos.0;
                        }
                        Role::Scroll(_) => {
                            // a row about every 36 CSS pixels, the list following the finger
                            let row = 36.0 * ctx.px as f64;
                            let lines = (pos.1 - f.start.1) / row;
                            out.drag_y += pos.1 - f.start.1;
                            f.start = pos;
                            if let Role::Scroll(acc) = &mut f.role {
                                *acc += lines;
                                let whole = acc.trunc();
                                *acc -= whole;
                                out.wheel += whole as f32;
                            }
                        }
                        Role::Stick => {
                            // a thumb past the edge drags the base along
                            let r = ctx.d(STICK_R) as f64;
                            let d = dist(f.start, pos);
                            if d > r {
                                let k = (d - r) / d;
                                f.start = (f.start.0 + (pos.0 - f.start.0) * k, f.start.1 + (pos.1 - f.start.1) * k);
                            }
                        }
                        _ => {}
                    }
                }
                Phase::Up | Phase::Cancel => {
                    let Some(i) = self.fingers.iter().position(|f| f.id == id) else { continue };
                    let f = self.fingers.remove(i);
                    let lifted = phase == Phase::Up;
                    match f.role {
                        Role::Pending => {
                            if lifted {
                                out.clicks.push((true, f.start));
                                out.clicks.push((false, f.start));
                                out.mouse = Some(f.start);
                            }
                            self.park = true;
                        }
                        Role::Press => {
                            out.clicks.push((false, pos));
                            out.mouse = Some(pos);
                            self.park = true;
                        }
                        Role::Scroll(_) => self.park = true,
                        Role::Ping => {
                            out.ping.push((false, pos));
                            out.mouse = Some(pos);
                            self.ping_armed = false;
                            self.park = true;
                        }
                        Role::Turn(false) if lifted => {
                            // a tap: a click there (the zoom buttons), and twice turns back
                            out.clicks.push((true, f.start));
                            out.clicks.push((false, f.start));
                            out.mouse = Some(f.start);
                            self.park = true;
                            if self.mini_tap.is_some_and(|t| now - t < 350) {
                                out.turn_reset = true;
                                self.mini_tap = None;
                            } else {
                                self.mini_tap = Some(now);
                            }
                        }
                        Role::Aim => {
                            if !ctx.aim_stick || f.moved {
                                self.last_aim = self.aim_of(&f, &ctx).or(self.last_aim);
                            }
                        }
                        Role::Button(Control::Ability) if lifted => {
                            let target = f.moved.then(|| self.ability_point(&f, &ctx));
                            self.ability_target = Some(target);
                            out.controls.push((Control::Ability, true));
                            out.controls.push((Control::Ability, false));
                        }
                        Role::Button(c) if lifted && !matches!(c, Control::Health | Control::Magic) => {
                            // only if it's let go on the button
                            if self.buttons.iter().any(|(b, r)| *b == c && on_circle(*r, pos)) {
                                if c == Control::Ping {
                                    self.ping_armed = !self.ping_armed;
                                }
                                out.controls.push((c, true));
                                out.controls.push((c, false));
                            }
                        }
                        _ => {}
                    }
                }
            }
        }
        // A finger held still presses.
        for f in &mut self.fingers {
            if f.role == Role::Pending && !f.moved && now - f.at >= HOLD_MS {
                f.role = Role::Press;
                out.clicks.push((true, f.start));
                out.mouse = Some(f.pos);
            }
        }
        // the aim's direction, kept while it's held
        if let Some(f) = self.fingers.iter().find(|f| f.role == Role::Aim).copied() {
            if let Some(a) = self.aim_of(&f, &ctx) {
                self.last_aim = Some(a);
            }
        }
        self.firing = self.fingers.iter().any(|f| f.role == Role::Aim && (!ctx.aim_stick || f.moved || self.last_aim.is_some()));
        out
    }

    /// The aim finger's direction on the screen, if it gives one.
    fn aim_of(&self, f: &Finger, ctx: &Ctx) -> Option<f64> {
        let (from, to) = if ctx.aim_stick { (f.start, f.pos) } else { (self.player, f.pos) };
        let (dx, dy) = (to.0 - from.0, to.1 - from.1);
        let dead = if ctx.aim_stick { DEAD * ctx.d(STICK_R) as f64 } else { 4.0 * ctx.px as f64 };
        (dx.hypot(dy) > dead).then(|| dy.atan2(dx))
    }

    /// Where a drag from the ability button puts it, on the screen.
    fn ability_point(&self, f: &Finger, ctx: &Ctx) -> (f64, f64) {
        let (dx, dy) = (f.pos.0 - f.start.0, f.pos.1 - f.start.1);
        let len = dx.hypot(dy).max(1e-6);
        let k = (len / (ABILITY_DRAG * (ctx.px * ctx.size) as f64)).min(1.0) * REACH_TILES * self.tile_px / len;
        (self.player.0 + dx * k, self.player.1 + dy * k)
    }

    /// The move stick's push, on the screen: a unit direction, (0, 0) at rest, `None` without a
    /// finger on it.
    pub fn walk(&self) -> Option<(f64, f64)> {
        let f = self.fingers.iter().find(|f| f.role == Role::Stick)?;
        let ctx = self.ctx?;
        let (dx, dy) = (f.pos.0 - f.start.0, f.pos.1 - f.start.1);
        let len = dx.hypot(dy);
        if len < DEAD * ctx.d(STICK_R) as f64 {
            return Some((0.0, 0.0));
        }
        Some((dx / len, dy / len))
    }

    /// The direction to fire this frame, on the screen, if the aim finger is down.
    pub fn fire_angle(&self) -> Option<f64> {
        self.firing.then_some(self.last_aim).flatten()
    }

    /// While the ability is dragged: where it would land, on the screen.
    pub fn ability_drag(&self) -> Option<(f64, f64)> {
        let ctx = self.ctx?;
        let f = self.fingers.iter().find(|f| f.role == Role::Button(Control::Ability) && f.moved)?;
        Some(self.ability_point(f, &ctx))
    }

    /// Forget every finger (the game's window lost the focus, the page was hidden).
    pub fn clear(&mut self) {
        self.fingers.clear();
        self.events.clear();
        self.firing = false;
        self.ping_armed = false;
    }

    /// Draw the controls. `state` is what they show.
    pub fn draw(&self, ui: &mut Ui, state: &Shown) {
        let Some(ctx) = self.ctx else { return };
        let a = state.alpha;
        let d = |v: f32| ctx.d(v);
        // the move stick: where the thumb is, or a faint ring where it would be
        let stick = self.fingers.iter().find(|f| f.role == Role::Stick);
        let idle_x = if ctx.left_handed { ctx.view_w * 0.84 } else { ctx.view_w * 0.16 };
        let (base, knob, held) = match stick {
            Some(f) => {
                let r = d(STICK_R) as f64;
                let (dx, dy) = (f.pos.0 - f.start.0, f.pos.1 - f.start.1);
                let len = dx.hypot(dy);
                let k = if len > r { r / len } else { 1.0 };
                (f.start, (f.start.0 + dx * k, f.start.1 + dy * k), true)
            }
            None => {
                let p = (idle_x as f64, (ctx.h - d(STICK_R + 34.0)) as f64);
                (p, p, false)
            }
        };
        let (bx, by) = (base.0 as f32, base.1 as f32);
        let k = if held { 1.0 } else { 0.45 };
        theme::fill(ui.renderer, circle(bx, by, d(STICK_R)), d(STICK_R), 0x0C0915, 0.32 * a * k);
        crate::pings::ring(ui, bx, by, d(STICK_R), d(STICK_R), d(2.5).max(1.0), color::BORDER_HI, 0.9 * a * k);
        theme::fill(ui.renderer, circle(knob.0 as f32, knob.1 as f32, d(KNOB_R)), d(KNOB_R), if held { color::ACCENT } else { color::CHIP_HI }, 0.8 * a * k);
        // the aim stick, while it's held
        if let Some(f) = self.fingers.iter().find(|f| f.role == Role::Aim) {
            if ctx.aim_stick {
                let r = d(STICK_R) as f64;
                let (dx, dy) = (f.pos.0 - f.start.0, f.pos.1 - f.start.1);
                let len = dx.hypot(dy);
                let k = if len > r { r / len } else { 1.0 };
                let (sx, sy) = (f.start.0 as f32, f.start.1 as f32);
                theme::fill(ui.renderer, circle(sx, sy, d(STICK_R)), d(STICK_R), 0x0C0915, 0.3 * a);
                crate::pings::ring(ui, sx, sy, d(STICK_R), d(STICK_R), d(2.5).max(1.0), color::DANGER, 0.8 * a);
                let (kx, ky) = ((f.start.0 + dx * k) as f32, (f.start.1 + dy * k) as f32);
                theme::fill(ui.renderer, circle(kx, ky, d(KNOB_R)), d(KNOB_R), color::DANGER, 0.75 * a);
            } else {
                let (x, y) = (f.pos.0 as f32, f.pos.1 as f32);
                crate::pings::ring(ui, x, y, d(30.0), d(30.0), d(2.5).max(1.0), color::DANGER, 0.8 * a);
            }
        }
        // a line out from the player the way the shots go
        let aim = if self.firing { self.last_aim } else { self.auto_aim.or(self.last_aim) };
        if let (Some(angle), true) = (aim, self.firing || state.autofire) {
            let (px, py) = (self.player.0 as f32, self.player.1 as f32);
            let (c, s) = (angle.cos() as f32, angle.sin() as f32);
            for i in 0..4 {
                let t = d(46.0) + i as f32 * d(16.0);
                let r = d(3.2 - i as f32 * 0.5);
                theme::fill(ui.renderer, circle(px + c * t, py + s * t, r), r, color::ACCENT_HI, (0.65 - i as f32 * 0.13) * a);
            }
        }
        // the ability's target, while it's dragged
        if let Some((x, y)) = self.ability_drag() {
            let (x, y) = (x as f32, y as f32);
            let (px, py) = (self.player.0 as f32, self.player.1 as f32);
            let steps = 10;
            for i in 1..steps {
                let t = i as f32 / steps as f32;
                theme::fill(ui.renderer, circle(px + (x - px) * t, py + (y - py) * t, d(2.2)), d(2.2), color::GOLD, 0.6 * a);
            }
            crate::pings::ring(ui, x, y, d(26.0), d(26.0), d(3.0), color::GOLD, 0.95);
            crate::pings::ring(ui, x, y, d(8.0), d(8.0), d(3.0), color::GOLD, 0.95);
        }
        for (c, r) in &self.buttons {
            let held = self.fingers.iter().any(|f| f.role == Role::Button(*c));
            let (cx, cy, rad) = (r[0] + r[2] / 2.0, r[1] + r[3] / 2.0, r[2] / 2.0);
            let on = match c {
                Control::Autofire => state.autofire,
                Control::Ping => held || self.ping_armed,
                _ => held,
            };
            // a dark glass disc, ringed, lit while held or on
            theme::fill(ui.renderer, circle(cx, cy, rad + d(2.0)), rad + d(2.0), 0x05030A, 0.55 * a);
            theme::fill(ui.renderer, *r, rad, if on { 0x3A2440 } else { color::PANEL_TOP }, 0.82 * a);
            crate::pings::ring(ui, cx, cy, rad, rad, d(2.0).max(1.0), if on || *c == Control::Nexus { color::ACCENT } else { color::BORDER_HI }, a);
            match c {
                Control::Ability => {
                    if state.ability_item > 0 {
                        ui.item_icon_faded(state.ability_item, 80, cx, cy, rad / 40.0 * 1.25, if state.cooldown > 0.0 { 0.45 * a } else { a });
                    }
                    if state.cooldown > 0.0 {
                        pie(ui, cx, cy, rad - d(2.0), state.cooldown, 0x000000, 0.55 * a);
                    }
                }
                Control::Health | Control::Magic => {
                    let (item, count) = if *c == Control::Health { (state.potions[0].0, state.potions[0].1) } else { (state.potions[1].0, state.potions[1].1) };
                    let fade = if count > 0 { a } else { 0.35 * a };
                    ui.item_icon_faded(item, 80, cx, cy, rad / 40.0 * 1.35, fade);
                    let size = d(12.0);
                    let t = count.to_string();
                    let w = ui.measure(&t, size, true);
                    let (tx, ty) = (cx + rad * 0.55 - w / 2.0, cy + rad * 0.3);
                    theme::fill(ui.renderer, [tx - d(3.0), ty - d(1.0), w + d(6.0), size * 1.25], d(5.0), 0x05030A, 0.75 * a);
                    ui.label(&t, tx, ty, size, true, if count > 0 { color::TEXT } else { color::TEXT_MUTED });
                }
                Control::Autofire => {
                    let size = d(10.0);
                    let t = crate::i18n::tr("Auto");
                    let w = ui.measure(t, size, true);
                    ui.label(t, cx - w / 2.0, cy - size * 0.62, size, true, if on { color::ACCENT_HI } else { color::TEXT_DIM });
                }
                Control::Nexus => {
                    // its keep, with its name under it
                    crate::hud::ui_icon_faded(ui, crate::hud::ui_icon::NEXUS, cx, cy - rad * 0.2, rad * 1.05, a);
                    let size = d(10.0);
                    let t = crate::i18n::tr("Nexus");
                    let w = ui.measure(t, size, true);
                    ui.label(t, cx - w / 2.0, cy + rad * 0.34, size, true, color::TEXT);
                }
                Control::Menu => {
                    let (w, th) = (rad * 0.95, d(2.4).max(1.0));
                    for i in -1..=1 {
                        ui.rect(cx - w / 2.0, cy + i as f32 * rad * 0.32 - th / 2.0, w, th, color::TEXT, a);
                    }
                }
                Control::Chat => {
                    // a text box to the page, so the phone's keyboard opens in the tap itself
                    // (an iPhone opens it no other way), ready for the chat box it opens
                    crate::textedit::boxes::shown(*r, "", false, false);
                    // a speech balloon
                    let (w, h) = (rad * 1.05, rad * 0.72);
                    let b = [cx - w / 2.0, cy - h / 2.0 - rad * 0.08, w, h];
                    theme::fill(ui.renderer, b, h * 0.35, color::TEXT, a);
                    let white = ui.renderer.white();
                    let (tx, ty) = (b[0] + w * 0.28, b[1] + h);
                    ui.renderer.triangle(white, [[tx - w * 0.1, ty - 1.0], [tx + w * 0.16, ty - 1.0], [tx - w * 0.14, ty + h * 0.36]], [[0.5, 0.5]; 3], Tint::color(color::TEXT, a));
                    for i in 0..3 {
                        let dot = d(2.0);
                        theme::fill(ui.renderer, circle(b[0] + w * (0.28 + i as f32 * 0.22), b[1] + h / 2.0, dot), dot, color::PANEL_TOP, a);
                    }
                }
                Control::Ping => {
                    crate::pings::icon(ui, crate::pings::LOOK, cx, cy, rad * 0.62, if on { color::ACCENT_HI } else { color::TEXT }, a);
                }
                Control::Fullscreen => {
                    let (h, th) = (rad * 0.42, d(2.4).max(1.0));
                    let l = rad * 0.3;
                    for (sx, sy) in [(-1.0f32, -1.0f32), (1.0, -1.0), (-1.0, 1.0), (1.0, 1.0)] {
                        let (x, y) = (cx + sx * h, cy + sy * h);
                        let hx = if sx < 0.0 { x } else { x - l };
                        let vy = if sy < 0.0 { y } else { y - l };
                        ui.rect(hx, y - th / 2.0, l, th, color::TEXT, a);
                        ui.rect(x - th / 2.0, vy, th, l, color::TEXT, a);
                    }
                }
            }
        }
    }
}

/// The page around the game: in the browser `web.rs`, elsewhere nothing.
pub mod page {
    #[cfg(target_arch = "wasm32")]
    pub use crate::web::{can_fullscreen, coarse_pointer, keyboard_took_focus, render_scale, safe_insets, toggle_fullscreen, vibrate};

    /// The screen is mainly touched (a phone or tablet).
    #[cfg(not(target_arch = "wasm32"))]
    pub fn coarse_pointer() -> bool {
        false
    }

    /// The screen's edges kept clear, in CSS pixels (left, top, right, bottom): a phone's notch,
    /// rounded corners and home bar. On the desktop, `--safe l,t,r,b` (tests).
    #[cfg(not(target_arch = "wasm32"))]
    pub fn safe_insets() -> [f32; 4] {
        static SAFE: std::sync::OnceLock<[f32; 4]> = std::sync::OnceLock::new();
        *SAFE.get_or_init(|| {
            let args: Vec<String> = std::env::args().collect();
            let arg = args.windows(2).find(|w| w[0] == "--safe").map(|w| w[1].clone()).unwrap_or_default();
            let v: Vec<f32> = arg.split(',').filter_map(|n| n.trim().parse().ok()).collect();
            if v.len() == 4 { [v[0], v[1], v[2], v[3]] } else { [0.0; 4] }
        })
    }

    /// The share of the window's pixels to draw.
    #[cfg(not(target_arch = "wasm32"))]
    pub fn render_scale(_scale_factor: f64) -> f64 {
        1.0
    }

    /// Whether the page can go fullscreen (not an iPhone's).
    #[cfg(not(target_arch = "wasm32"))]
    pub fn can_fullscreen() -> bool {
        false
    }

    #[cfg(not(target_arch = "wasm32"))]
    pub fn toggle_fullscreen() {}

    /// Whether the game lost the focus only to the phone's keyboard.
    #[cfg(not(target_arch = "wasm32"))]
    pub fn keyboard_took_focus() -> bool {
        false
    }

    /// A short buzz (Android).
    #[cfg(not(target_arch = "wasm32"))]
    pub fn vibrate(_ms: u32) {}
}

/// What the controls show this frame.
#[derive(Debug, Default)]
pub struct Shown {
    pub alpha: f32,
    pub autofire: bool,
    /// The ability's item, and how much of its cooldown is left (0 to 1).
    pub ability_item: i32,
    pub cooldown: f32,
    /// The health and magic potions: their items and how many are stacked.
    pub potions: [(i32, i32); 2],
}

/// A phone held upright: the game asks for it on its side, a phone turning to show how.
pub fn draw_turn_sideways(ui: &mut Ui, px: f32, now: i32) {
    let (w, h) = ui.renderer.size();
    let (w, h) = (w as f32, h as f32);
    theme::fill(ui.renderer, [0.0, 0.0, w, h], 0.0, color::BACKGROUND, 0.97);
    let d = |v: f32| v * px;
    let (cx, cy) = (w / 2.0, h / 2.0 - d(40.0));
    // a phone, turning a quarter and back every few seconds
    let t = (now % 3200) as f32 / 3200.0;
    // upright, turning, on its side, back
    let turn = match t {
        t if t < 0.15 => 0.0,
        t if t < 0.45 => (t - 0.15) / 0.3,
        t if t < 0.85 => 1.0,
        t => 1.0 - (t - 0.85) / 0.15,
    };
    let eased = turn * turn * (3.0 - 2.0 * turn);
    let angle = -eased * std::f32::consts::FRAC_PI_2;
    let (pw, ph) = (d(46.0), d(84.0));
    let (c, s) = (angle.cos(), angle.sin());
    let corner = |x: f32, y: f32| [cx + x * c - y * s, cy + x * s + y * c];
    let white = ui.renderer.white();
    let quad = |ui: &mut Ui, hw: f32, hh: f32, rgb: u32| {
        let p = [corner(-hw, -hh), corner(hw, -hh), corner(hw, hh), corner(-hw, hh)];
        let tint = Tint::color(rgb, 1.0);
        ui.renderer.triangle(white, [p[0], p[1], p[2]], [[0.5, 0.5]; 3], tint);
        ui.renderer.triangle(white, [p[0], p[2], p[3]], [[0.5, 0.5]; 3], tint);
    };
    quad(ui, pw / 2.0, ph / 2.0, color::ACCENT);
    quad(ui, pw / 2.0 - d(4.0), ph / 2.0 - d(9.0), color::PANEL_TOP);
    let size = d(17.0);
    let line = crate::i18n::tr("Turn your phone sideways to play");
    let lw = ui.measure(line, size, true).min(w - d(32.0));
    ui.label_fit(line, (w - lw) / 2.0, cy + d(70.0), w - d(32.0), size, true, color::TEXT);
}

/// A pie over a circle, `part` (0 to 1) of it, from the top going round clockwise.
fn pie(ui: &mut Ui, cx: f32, cy: f32, r: f32, part: f32, rgb: u32, alpha: f32) {
    let n = 40;
    let white = ui.renderer.white();
    let tint = Tint::color(rgb, alpha);
    let end = part.clamp(0.0, 1.0) * std::f32::consts::TAU;
    let at = |t: f32| [cx + r * (t - std::f32::consts::FRAC_PI_2).cos(), cy + r * (t - std::f32::consts::FRAC_PI_2).sin()];
    let steps = ((n as f32 * part).ceil() as usize).max(1);
    for i in 0..steps {
        let (t0, t1) = (end * i as f32 / steps as f32, end * (i + 1) as f32 / steps as f32);
        ui.renderer.triangle(white, [[cx, cy], at(t0), at(t1)], [[0.5, 0.5]; 3], tint);
    }
}

/// An enemy a shot could hit: shots pass through an Invincible one (`combat.rs`), so aiming at it
/// would waste them (the Beachzone's crabs, while their ball is what to shoot).
pub fn hittable(o: &bsk_world::GameObj, data: &bsk_data::GameData) -> bool {
    !o.dead && data.objects.get(&o.object_type).is_some_and(|d| d.enemy) && !bsk_world::condition::has(o.conditions(), bsk_world::condition::INVINCIBLE)
}

/// Of the enemies near the player, the one closest to `angle` (world radians) within `cone`,
/// weighing nearness: the angle to it. Touch's aim assist (`Settings::aim_assist`).
pub fn assist(world: &bsk_world::World, data: &bsk_data::GameData, angle: f64, cone: f64, range: f64) -> Option<f64> {
    let me = world.player()?;
    world
        .objects
        .values()
        .filter(|o| hittable(o, data))
        .filter_map(|o| {
            let (dx, dy) = (o.x - me.x, o.y - me.y);
            let d = dx.hypot(dy);
            if d > range || d < 1e-6 {
                return None;
            }
            let a = dy.atan2(dx);
            let off = ((a - angle + std::f64::consts::PI).rem_euclid(std::f64::consts::TAU) - std::f64::consts::PI).abs();
            (off <= cone).then_some((off + d * 0.02, a))
        })
        .min_by(|x, y| x.0.total_cmp(&y.0))
        .map(|(_, a)| a)
}

/// The nearest enemy within `range` tiles: its place in the world.
pub fn nearest_enemy(world: &bsk_world::World, data: &bsk_data::GameData, range: f64) -> Option<(f64, f64)> {
    let me = world.player()?;
    world
        .objects
        .values()
        .filter(|o| hittable(o, data))
        .map(|o| (o.x, o.y, (o.x - me.x).hypot(o.y - me.y)))
        .filter(|o| o.2 <= range)
        .min_by(|a, b| a.2.total_cmp(&b.2))
        .map(|(x, y, _)| (x, y))
}

#[cfg(test)]
mod tests {
    use super::*;

    fn ctx(controls: bool, scrollable: bool) -> Ctx {
        Ctx { controls, scrollable, h: 800.0, view_w: 1200.0, px: 2.0, left_handed: false, aim_stick: true, fullscreen: false, size: 1.0, minimap: None, minimap_end: 0.0, card: None, safe: [0.0; 4], nexus: true }
    }

    fn centre(c: Control, ctx: &Ctx) -> (f64, f64) {
        let r = Touch::layout(ctx).into_iter().find(|(b, _)| *b == c).unwrap().1;
        ((r[0] + r[2] / 2.0) as f64, (r[1] + r[3] / 2.0) as f64)
    }

    #[test]
    fn the_buttons_keep_clear_of_the_open_card() {
        let card = [800.0, 8.0, 390.0, 780.0];
        for left_handed in [false, true] {
            let c = Ctx { card: Some(card), left_handed, fullscreen: true, ..ctx(true, false) };
            for (b, r) in Touch::layout(&c) {
                assert!(r[0] >= 0.0 && r[0] + r[2] <= card[0], "{b:?} at {r:?}, left-handed {left_handed}");
            }
        }
    }

    /// On phones, at every button size: the Nexus button overlaps no other button, nor the
    /// minimap, and stays on the screen.
    #[test]
    fn the_nexus_button_is_clear_of_everything() {
        for (w, h, safe) in [(852, 393, [59.0, 0.0, 16.0, 21.0]), (852, 393, [16.0, 0.0, 59.0, 21.0]), (667, 375, [0.0; 4]), (915, 412, [0.0; 4])] {
            let lay = crate::hud::Layout::fitted(w, h, safe, Some(1.0));
            for size in [crate::options::TOUCH_SIZE_MIN, 1.0, 1.15, crate::options::TOUCH_SIZE_MAX] {
                for left_handed in [false, true] {
                    let c = Ctx { h: h as f32, view_w: lay.column()[0], px: 1.0, size, left_handed, fullscreen: true, minimap: Some(lay.minimap_box()), minimap_end: lay.zoom_under()[0][1] + lay.zoom_under()[0][3], safe, ..ctx(true, false) };
                    let all = Touch::layout(&c);
                    let n = all.iter().find(|b| b.0 == Control::Nexus).unwrap().1;
                    let at = format!("{w}x{h}, size {size}, left-handed {left_handed}: {n:?}");
                    assert!(n[0] >= safe[0] && n[1] >= safe[1], "{at}");
                    let m = lay.minimap_box();
                    assert!(n[0] + n[2] <= m[0] || n[1] >= c.minimap_end, "over the minimap, {at}");
                    for (b, r) in all.iter().filter(|b| b.0 != Control::Nexus) {
                        let gap = (n[0] + n[2] / 2.0 - r[0] - r[2] / 2.0).hypot(n[1] + n[3] / 2.0 - r[1] - r[3] / 2.0) - (n[2] + r[2]) / 2.0;
                        assert!(gap >= 4.0, "{b:?} {gap} away, {at}");
                    }
                }
            }
        }
        // none in the Nexus itself
        let c = Ctx { nexus: false, ..ctx(true, false) };
        assert!(Touch::layout(&c).iter().all(|b| b.0 != Control::Nexus));
    }

    #[test]
    fn the_ping_button_makes_the_next_finger_ping() {
        let mut t = Touch::default();
        let c = ctx(true, false);
        let at = centre(Control::Ping, &c);
        t.update(0, c);
        t.event(1, Phase::Down, at);
        t.event(1, Phase::Up, at);
        t.update(10, c);
        assert!(t.ping_armed);
        // the next finger, even where the aim would be, is the middle button
        t.event(2, Phase::Down, (900.0, 500.0));
        let out = t.update(20, c);
        assert_eq!(out.ping, vec![(true, (900.0, 500.0))]);
        assert_eq!(t.fire_angle(), None);
        t.event(2, Phase::Up, (930.0, 480.0));
        let out = t.update(30, c);
        assert_eq!(out.ping, vec![(false, (930.0, 480.0))]);
        assert!(!t.ping_armed, "one ping a press");
    }

    #[test]
    fn the_minimap_turns_the_camera_and_twice_tapped_turns_it_back() {
        let mut t = Touch::default();
        let c = Ctx { minimap: Some([700.0, 20.0, 200.0, 200.0]), ..ctx(true, false) };
        t.event(1, Phase::Down, (750.0, 100.0));
        t.update(0, c);
        t.event(1, Phase::Move, (850.0, 100.0));
        let out = t.update(10, c);
        assert!(out.clicks.is_empty());
        assert!((out.turn - std::f64::consts::FRAC_PI_4).abs() < 1e-9, "half the map across, an eighth of a turn");
        assert!(t.turning());
        t.event(1, Phase::Up, (850.0, 100.0));
        let out = t.update(20, c);
        assert!(out.clicks.is_empty() && !out.turn_reset);
        // two taps: clicks (its zoom buttons), then back to the start
        for (i, at) in [(2, 100), (3, 300)] {
            t.event(i, Phase::Down, (760.0, 60.0));
            t.event(i, Phase::Up, (760.0, 60.0));
            let out = t.update(at, c);
            assert_eq!(out.clicks.len(), 2);
            assert_eq!(out.turn_reset, i == 3);
        }
    }

    #[test]
    fn a_scrolling_finger_says_how_far_it_moved() {
        let mut t = Touch::default();
        t.event(1, Phase::Down, (100.0, 300.0));
        t.update(0, ctx(false, true));
        t.event(1, Phase::Move, (100.0, 340.0));
        t.update(10, ctx(false, true));
        t.event(1, Phase::Move, (100.0, 370.0));
        let out = t.update(20, ctx(false, true));
        assert_eq!(out.drag_y, 30.0);
    }

    #[test]
    fn a_tap_clicks_where_it_landed() {
        let mut t = Touch::default();
        t.event(1, Phase::Down, (100.0, 100.0));
        let out = t.update(0, ctx(false, true));
        assert!(out.clicks.is_empty(), "no press yet where a list may scroll");
        t.event(1, Phase::Move, (104.0, 103.0));
        t.event(1, Phase::Up, (104.0, 103.0));
        let out = t.update(50, ctx(false, true));
        assert_eq!(out.clicks, vec![(true, (100.0, 100.0)), (false, (100.0, 100.0))]);
        // the next frame takes the mouse away
        let out = t.update(70, ctx(false, true));
        assert_eq!(out.mouse, Some((-10_000.0, -10_000.0)));
    }

    #[test]
    fn a_drag_up_or_down_scrolls_and_never_clicks() {
        let mut t = Touch::default();
        t.event(1, Phase::Down, (100.0, 300.0));
        t.update(0, ctx(false, true));
        t.event(1, Phase::Move, (102.0, 340.0));
        t.update(10, ctx(false, true));
        t.event(1, Phase::Move, (102.0, 340.0 + 72.0 * 3.0));
        let out = t.update(20, ctx(false, true));
        assert_eq!(out.wheel, 3.0);
        t.event(1, Phase::Up, (102.0, 556.0));
        let out = t.update(30, ctx(false, true));
        assert!(out.clicks.is_empty());
    }

    #[test]
    fn a_finger_held_still_presses_and_drags() {
        let mut t = Touch::default();
        t.event(1, Phase::Down, (100.0, 100.0));
        t.update(0, ctx(false, true));
        let out = t.update(HOLD_MS, ctx(false, true));
        assert_eq!(out.clicks, vec![(true, (100.0, 100.0))]);
        t.event(1, Phase::Move, (300.0, 100.0));
        let out = t.update(HOLD_MS + 10, ctx(false, true));
        assert_eq!(out.mouse, Some((300.0, 100.0)));
        t.event(1, Phase::Up, (300.0, 100.0));
        let out = t.update(HOLD_MS + 20, ctx(false, true));
        assert_eq!(out.clicks, vec![(false, (300.0, 100.0))]);
    }

    #[test]
    fn without_lists_a_finger_presses_at_once() {
        let mut t = Touch::default();
        t.event(1, Phase::Down, (100.0, 100.0));
        let out = t.update(0, ctx(false, false));
        assert_eq!(out.clicks, vec![(true, (100.0, 100.0))]);
    }

    #[test]
    fn the_sticks_move_and_aim() {
        let mut t = Touch::default();
        // the left of the world walks, the right aims
        t.event(1, Phase::Down, (300.0, 600.0));
        t.event(2, Phase::Down, (900.0, 500.0));
        t.update(0, ctx(true, false));
        assert_eq!(t.walk(), Some((0.0, 0.0)));
        assert_eq!(t.fire_angle(), None, "the aim stick hasn't been pushed");
        t.event(1, Phase::Move, (300.0, 500.0));
        t.event(2, Phase::Move, (1000.0, 500.0));
        t.update(10, ctx(true, false));
        let (x, y) = t.walk().unwrap();
        assert!(x.abs() < 1e-9 && (y + 1.0).abs() < 1e-9, "up");
        assert_eq!(t.fire_angle(), Some(0.0), "right");
        // a thumb run far past the edge drags the base after it
        t.event(1, Phase::Move, (300.0, 100.0));
        t.update(20, ctx(true, false));
        t.event(1, Phase::Move, (300.0, 140.0));
        t.update(30, ctx(true, false));
        assert_eq!(t.walk(), Some((0.0, -1.0)), "still up, at once");
        t.event(2, Phase::Up, (1000.0, 500.0));
        t.update(40, ctx(true, false));
        assert_eq!(t.fire_angle(), None);
        assert_eq!(t.last_aim, Some(0.0), "kept for autofire");
    }

    #[test]
    fn the_hud_and_the_top_left_stay_the_interface() {
        let mut t = Touch::default();
        t.hud = vec![[1200.0, 0.0, 400.0, 800.0]];
        t.event(1, Phase::Down, (1300.0, 400.0));
        t.event(2, Phase::Down, (50.0, 50.0));
        let out = t.update(0, ctx(true, false));
        assert_eq!(out.clicks, vec![(true, (1300.0, 400.0))], "one finger is the mouse; the other does nothing");
        assert_eq!(t.walk(), None);
    }

    #[test]
    fn buttons_act_as_they_are_let_go_on() {
        let mut t = Touch::default();
        t.update(0, ctx(true, false));
        let menu = Touch::layout(&ctx(true, false)).into_iter().find(|b| b.0 == Control::Menu).unwrap().1;
        let mid = ((menu[0] + menu[2] / 2.0) as f64, (menu[1] + menu[3] / 2.0) as f64);
        t.event(1, Phase::Down, mid);
        assert!(t.update(10, ctx(true, false)).controls.is_empty());
        t.event(1, Phase::Up, mid);
        assert_eq!(t.update(20, ctx(true, false)).controls, vec![(Control::Menu, true), (Control::Menu, false)]);
        // slid off first: nothing
        t.event(2, Phase::Down, mid);
        t.update(30, ctx(true, false));
        t.event(2, Phase::Up, (mid.0 + 300.0, mid.1 + 300.0));
        assert!(t.update(40, ctx(true, false)).controls.is_empty());
    }

    #[test]
    fn the_ability_dragged_lands_where_it_points() {
        let mut t = Touch { player: (600.0, 430.0), tile_px: 50.0, ..Default::default() };
        let c = ctx(true, false);
        t.update(0, c);
        let ab = Touch::layout(&c)[0].1;
        let mid = ((ab[0] + ab[2] / 2.0) as f64, (ab[1] + ab[3] / 2.0) as f64);
        t.event(1, Phase::Down, mid);
        t.update(10, c);
        // dragged left, past the full reach
        t.event(1, Phase::Move, (mid.0 - 1000.0, mid.1));
        t.event(1, Phase::Up, (mid.0 - 1000.0, mid.1));
        let out = t.update(20, c);
        assert!(out.controls.contains(&(Control::Ability, true)));
        let (x, y) = t.ability_target.unwrap().unwrap();
        assert!((x - (600.0 - REACH_TILES * 50.0)).abs() < 1e-6 && (y - 430.0).abs() < 1e-6);
    }

    #[test]
    fn left_handed_swaps_the_sides() {
        let mut c = ctx(true, false);
        c.left_handed = true;
        let mut t = Touch::default();
        t.event(1, Phase::Down, (1000.0, 600.0));
        t.update(0, c);
        assert_eq!(t.walk(), Some((0.0, 0.0)));
        let ab = Touch::layout(&c)[0].1;
        assert!(ab[0] < 600.0, "the ability on the left");
    }
}
