//! A frame of the client: the input since the last, the game moved on, and everything drawn. The
//! parts are run in this order by `App::frame`; what one works out for the later ones is in `Now`.

use super::*;

/// What a frame's parts work with.
#[derive(Clone, Copy)]
struct Now {
    now: i32,
    /// Milliseconds since the last frame.
    dt: i32,
    lay: hud::Layout,
    show: view::Show,
    mouse: (f64, f64),
    walk: Walk,
    /// Firing without the mouse: autofire, or a script's fire key.
    wants_fire: bool,
    scripted_fire: bool,
    /// The ability key is held; `ability`: it (or its touch button) was just pressed.
    ability_down: bool,
    ability: bool,
    /// How far the view is shaken, in tiles.
    jitter: (f64, f64),
    /// Leave the game for the character list once it's drawn (an NPC sent us).
    to_chars: bool,
}

/// The way walked and the view turned by the keys (or the sticks) this frame.
#[derive(Clone, Copy)]
struct Walk {
    keys: (f64, f64),
    rotate: f64,
    reset_angle: bool,
    touch_turn: f64,
    bag_preview: bool,
}

/// What the player aims at this frame.
struct Aims {
    camera: view::Camera,
    /// The farthest corner of the view from us, in tiles.
    view_radius: f64,
    fire: Option<f64>,
    ability_at: Option<(f64, f64, f64)>,
    ability_release: Option<(f64, f64, f64)>,
    aim_at: Option<f64>,
    ping: Option<bsk_proto::PingMark>,
}

/// The Changelog window's versions, and what's coming next.
type ChangelogText = (Vec<bsk_update::Entry>, Option<String>);

/// What the panel and its windows show of the game besides the world.
fn social(game: &Game, now: i32) -> hud::Social<'_> {
    hud::Social {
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
    }
}

/// Whether `pos` is over the HUD's boxes (and the interact area while it shows), not the world.
fn on_hud(lay: &hud::Layout, panel: Option<&hud::Panel>, pos: (f64, f64)) -> bool {
    panel.map_or(lay.on_panel(pos.0, pos.1), |p| p.on_hud(lay, pos))
}

impl App {
    pub(super) fn frame(&mut self) {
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
        self.take_paste();
        self.advance();
        #[cfg(not(target_arch = "wasm32"))]
        self.advance_update();
        self.note_version(now);
        self.front.version_line = self.version_line();
        // What the Changelog window shows, when it's open.
        let changelog = if self.changelog.open { self.changelog_entries() } else { (Vec::new(), None) };
        // The Changelog window takes the clicks while it's open; the note takes its own.
        if self.changelog.open {
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                self.changelog.click(pos);
            }
        } else {
            let changelog = &mut self.changelog;
            self.clicks.retain(|&(down, pos)| !(down && changelog.click(pos)));
        }
        prof::mark("advance");
        self.update_audio(now);
        let walk = self.walk_input();
        self.run_scripts(now);
        let pressed = std::mem::take(&mut self.pressed);
        let scripted_fire = self.scripted_key(now) == Some(KeyCode::F23);
        let wants_fire = self.autofire || scripted_fire;
        // the ability key held now: a held ability (the ninja stars) is thrown when it comes up
        let ability_keys: Vec<KeyCode> = self.settings.key(options::Bind::Ability).into_iter().collect();
        let ability_down = self.held(&ability_keys);
        let mouse = self.mouse;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { renderer, .. } = &mut **loaded;
        renderer.set_vsync(!(self.settings.unlock_fps || self.bench.is_some()));
        let (glow, vivid) = look_arg().unwrap_or((self.settings.glow, self.settings.vivid));
        renderer.set_look(look(glow, vivid, brightness_arg().unwrap_or(self.settings.brightness)));
        // HDR: SDR white where Windows puts it, and the glow up to twice as bright again.
        let hdr = self.settings.hdr.then(|| bsk_render::Hdr { paper: self.hdr_paper.unwrap_or(1.0), headroom: 2.0 });
        renderer.set_hdr(hdr);
        let lay = layout_for(renderer.size(), self.touch.on, touch_px(&self.window, self.input_k), self.hud.card_open);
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
        let mut f = Now { now, dt, lay, show, mouse, walk, wants_fire, scripted_fire, ability_down, ability: false, jitter: (0.0, 0.0), to_chars: false };
        if matches!(self.phase, Phase::Menu) {
            self.menu_frame(&f, &changelog);
            return;
        }
        if self.held_back(now) {
            return;
        }
        let Some(panel) = self.play_frame(&mut f, pressed) else { return };
        let panel = panel.as_ref();
        if self.touch.on {
            // fingers fire by the aim, never as the mouse
            self.mouse_down = false;
        }
        let window_over = open_window!(self).is_some();
        let aims = self.aim(&f, panel, window_over);
        if let Some(loaded) = &mut self.loaded {
            loaded.renderer.begin();
        }
        if let Some(aims) = &aims {
            self.draw_world(&f, &aims.camera);
        }
        self.draw_hud(&f, panel);
        if let Some(aims) = aims {
            self.act(&f, aims);
        }
        self.draw_windows(&f, panel, window_over);
        self.draw_over(&f, panel, &changelog);
        self.finish_frame(now);
        if f.to_chars {
            self.leave_game(None);
        }
    }

    /// Text pasted into whichever window or box takes it.
    fn take_paste(&mut self) {
        let Some(text) = textedit::clipboard::take_pasted() else { return };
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

    /// The way walked and the view turned by the keys, the sticks or --walk-to.
    fn walk_input(&mut self) -> Walk {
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
        Walk { keys, rotate, reset_angle, touch_turn, bag_preview }
    }

    /// The scripts of a test run: fingers, mouse steps and keys that are due.
    fn run_scripts(&mut self, now: i32) {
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
    }

    /// A frame of the screens outside the game.
    fn menu_frame(&mut self, f: &Now, changelog: &ChangelogText) {
        let Now { now, dt, lay, show, mouse, .. } = *f;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { renderer, sprites, data, redrawer, fonts, text, .. } = &mut **loaded;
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
        self.changelog.draw(&mut ui, w as f32, h as f32, &changelog.0, version::VERSION, changelog.1.as_deref(), mouse);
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
    }

    /// What keeps the mouse from the game: the Duat's crawl, dying, being a ghost, the Escape menu.
    /// True when the menu left the game.
    fn held_back(&mut self, now: i32) -> bool {
        let Some(loaded) = self.loaded.as_mut() else { return false };
        let Loaded { data, .. } = &mut **loaded;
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
                self.chat_input = None;
                self.chat_history.reset_navigation();
                self.hud.drag = None;
                for w in Win::ALL.into_iter().filter(|w| w.closes_at_death()) {
                    close_window!(self, w);
                }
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
                for w in Win::ALL.into_iter().filter(|w| w.closed_to_ghosts()) {
                    close_window!(self, w);
                }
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
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                choice = choice.or(screens::menu_click(&self.menu_buttons, pos));
            }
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
                    return true;
                }
                Some(screens::MenuChoice::Logout) => {
                    self.leave_game(None);
                    self.logout();
                    return true;
                }
                None => {}
            }
        }
        false
    }

    /// The game's part of a frame before it's drawn: the keys and clicks since the last, its
    /// windows and the world moved on. Gives the HUD's panel; `None` when we left the game.
    fn play_frame(&mut self, f: &mut Now, pressed: Vec<KeyCode>) -> Option<Option<hud::Panel>> {
        let Now { now, lay, .. } = *f;
        let loaded = self.loaded.as_mut()?;
        let Loaded { data, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return None };
        game.expire_visit(now);
        // The panel as it stands, for clicks and number keys.
        let built = game.world.as_ref().map(|w| hud::Panel::new(&lay, w, data, &self.hud, &social(game, now)));
        self.hud.see_interact(built.as_ref().and_then(|p| p.interact.as_ref()).map(|t| t.id), now);
        let actions = self.press_binds(f, pressed, built.as_ref());
        self.open_for_tests(f);
        if !self.chat_and_options_clicks() {
            return None;
        }
        self.trade_windows(f);
        self.quest_windows(now);
        self.keeper_windows(f);
        self.npc_windows(now);
        self.panel_clicks(f, built.as_ref(), actions);
        self.advance_game(f, built.as_ref());
        Some(built)
    }

    /// The bound keys pressed (and the touch buttons), giving what they do to the panel's slots.
    fn press_binds(&mut self, f: &mut Now, pressed: Vec<KeyCode>, built: Option<&hud::Panel>) -> Vec<hud::Action> {
        let now = f.now;
        let mut actions = Vec::new();
        let Some(loaded) = self.loaded.as_mut() else { return actions };
        let Loaded { data, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return actions };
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
                Some(Bind::Interact) => match built.and_then(|p| p.interact.clone()) {
                    Some(hud::Interact { id, kind: hud::InteractKind::Portal, .. }) => game.enter_portal(id, data),
                    Some(hud::Interact { id, kind: hud::InteractKind::Shop { .. }, .. }) => game.buy(id, None),
                    Some(hud::Interact { kind: hud::InteractKind::Npc { kind, .. }, .. }) => {
                        f.to_chars |= npc_open(kind, game, &mut self.npcs, &mut self.market, &mut self.forge, &mut self.forge_acts, (&mut self.quests, &mut self.quest_acts), (&mut self.pass, &mut self.pass_acts), (&mut self.community, &mut self.community_acts), (&mut self.collection, &mut self.pet_pen, &mut self.key_pets, &mut self.keeper_acts), self.front.list.as_ref(), data);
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
                Some(Bind::Ability) => f.ability = true,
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
                Some(Bind::Track) if !game.haunting() => {
                    self.track.show(game.tracker.want);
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
                    if let Some(p) = built {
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
        actions
    }

    /// The windows a test run asked for (--npc, --chat, --champions), once we're in the world.
    fn open_for_tests(&mut self, f: &mut Now) {
        let now = f.now;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { data, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return };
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
                    f.to_chars |= npc_open(kind, game, &mut self.npcs, &mut self.market, &mut self.forge, &mut self.forge_acts, (&mut self.quests, &mut self.quest_acts), (&mut self.pass, &mut self.pass_acts), (&mut self.community, &mut self.community_acts), (&mut self.collection, &mut self.pet_pen, &mut self.key_pets, &mut self.keeper_acts), self.front.list.as_ref(), data);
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
            if let Some(text) = self.track_test.take_if(|_| game.tracker.list.is_some() && self.say.is_empty()) {
                self.track.show(None);
                self.track.key(KeyCode::KeyA, Some(&text));
            }
            if let Some(board) = self.champions_test.take() {
                self.npcs.open(npc::Window::Champions(Box::new(champions::View::at(Some(&board)))));
                self.npcs.reload_at = Some(0);
            }
        }
    }

    /// The clicks the chat box and the options window take. False when an option left the game.
    fn chat_and_options_clicks(&mut self) -> bool {
        let Some(loaded) = self.loaded.as_mut() else { return true };
        let Loaded { data, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return true };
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
            return false;
        }
        true
    }

    /// The Marketplace's, the forge's and the vault's clicks, and the server's answers to them.
    fn trade_windows(&mut self, f: &Now) {
        let Now { now, lay, .. } = *f;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { data, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return };
        // The market window: its clicks, and the server's answers.
        let mut market_acts = Vec::new();
        if self.market.open {
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                market_acts.extend(self.market.click(pos, data));
            }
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
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                forge_acts.extend(self.forge.click(pos, data));
            }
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
    }

    /// The quest log and the Realm Pass, and the banners and cards over the game: their clicks and
    /// the server's answers.
    fn quest_windows(&mut self, now: i32) {
        let Phase::Playing(game) = &mut self.phase else { return };
        // The quest log: a click on a popup opens it; while open it takes the mouse.
        if open_window!(self, Win::OVER_TOASTS).is_none() {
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
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                quest_acts.extend(self.quests.click(pos));
            }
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
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                pass_acts.extend(self.pass.click(pos));
            }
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
        if open_window!(self, Win::OVER_BANNERS).is_none() {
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
        if open_window!(self, Win::OVER_BANNERS).is_none() {
            let (window, acts) = (&mut self.community, &mut self.community_acts);
            self.clicks.retain(|&(down, pos)| match down.then(|| window.banner_click(pos)).flatten() {
                Some(act) => {
                    acts.extend(act);
                    false
                }
                None => true,
            });
        }
    }

    /// The Collection, the Pen Keeper, the key pets, the Scrying Glass (and a replay from it) and
    /// the community goals: their clicks and the server's answers.
    fn keeper_windows(&mut self, f: &Now) {
        let Now { now, dt, mouse, .. } = *f;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { data, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return };
        // the Collection and the Pen Keeper: while open they take the mouse
        if self.collection.open {
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                self.collection.click(pos);
            }
        }
        if self.pet_pen.open {
            // presses only: a release outside the window (after the press that opened it)
            // closed it
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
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
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                self.keeper_acts.extend(self.key_pets.click(pos).map(KeeperAct::KeyPets));
            }
        }
        if self.track.open {
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                self.track_acts.extend(self.track.click(pos));
            }
        }
        self.track_acts.extend(self.track.due(now));
        for act in std::mem::take(&mut self.track_acts) {
            if act != track::Act::Ask {
                log::info!("track: {act:?}");
            }
            game.track(act, now);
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
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                self.glass.click(pos);
            }
            self.right_clicks.clear();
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
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                community_acts.extend(self.community.click(pos));
            }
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
    }

    /// An NPC's window: it takes the keyboard and the mouse while it's open.
    fn npc_windows(&mut self, now: i32) {
        let Phase::Playing(game) = &mut self.phase else { return };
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
            for pos in windows::take_presses(&mut self.clicks, &mut self.mouse_down) {
                npc_acts.extend(self.npcs.click(pos, me));
            }
        }
        for act in npc_acts {
            if let Some(board) = npc_act(act, game, &mut self.npcs, now) {
                if let (Some(endpoint), Some((email, password))) = (&self.endpoint, &self.account) {
                    self.npc_request = Some((NpcRequest::SetBoard, endpoint.set_guild_board(email, password, &board)));
                }
            }
        }
    }

    /// The clicks left for the HUD and the world, and what the panel's slots and buttons do.
    fn panel_clicks(&mut self, f: &mut Now, built: Option<&hud::Panel>, mut actions: Vec<hud::Action>) {
        let Now { now, lay, .. } = *f;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { data, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return };
        if let Some(p) = built {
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
                    // what's tracked: stop, teleport nearer, or open the window at it
                    let (taken, act) = self.track.click_box(pos, game.tracker.want);
                    self.track_acts.extend(act);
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
                if let hud::Action::Button(hud::Button::Track) = action {
                    if !game.haunting() {
                        self.track.show(game.tracker.want);
                        self.keys.clear();
                    }
                    continue;
                }
                if let hud::Action::Button(hud::Button::Vault) = action {
                    if let Some(act) = self.vault.show(now) {
                        game.vault(act, now);
                    }
                    continue;
                }
                if let hud::Action::Button(hud::Button::Npc(kind)) = action {
                    f.to_chars |= npc_open(kind, game, &mut self.npcs, &mut self.market, &mut self.forge, &mut self.forge_acts, (&mut self.quests, &mut self.quest_acts), (&mut self.pass, &mut self.pass_acts), (&mut self.community, &mut self.community_acts), (&mut self.collection, &mut self.pet_pen, &mut self.key_pets, &mut self.keeper_acts), self.front.list.as_ref(), data);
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
            if let Some(p) = built {
                auto_drink(game, p, now, data, &mut self.auto_drunk, self.settings.auto_drink, self.settings.auto_realm);
            }
        }
    }

    /// The game moved on: the lines said, the server's messages, the walk, and the effects.
    fn advance_game(&mut self, f: &mut Now, built: Option<&hud::Panel>) {
        let Now { now, dt, lay, .. } = *f;
        let Walk { keys, rotate, reset_angle, touch_turn, .. } = f.walk;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { data, sprites, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return };
        self.touch.hud = built.map(|p| p.hud_rects(&lay)).unwrap_or_else(|| lay.hud_boxes().collect());
        self.touch.hud.extend(self.found_us.rect());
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
        let mut jitter = game.particles.jitter(now);
        let rumble = game.arena_ring.jitter(now);
        jitter = (jitter.0 + rumble.0, jitter.1 + rumble.1);
        if let Some(d) = &game.dying {
            let (x, y) = death::shake(d, now);
            jitter = (jitter.0 + x, jitter.1 + y);
        }
        game.merchant_balloons(now, data);
        f.jitter = jitter;
        prof::mark("effects");
    }

    /// Where we look and what we aim at, by the mouse, the sticks or a script. `None` until we're
    /// in the world.
    fn aim(&mut self, f: &Now, panel: Option<&hud::Panel>, window_over: bool) -> Option<Aims> {
        let Now { now, lay, mouse, scripted_fire, ability_down, ability, jitter, .. } = *f;
        let script_aim = self.script_aim;
        let wants_fire = (self.mouse_down && self.hud.drag.is_none()) || f.wants_fire;
        let touch_on = self.touch.on;
        let touch_cast = if touch_on { self.touch.ability_target.take() } else { None };
        let assist = self.settings.aim_assist;
        let over_hud = |pos: (f64, f64)| on_hud(&lay, panel, pos);
        // Pings wait while a window has the mouse.
        let windows_open = window_over || self.hud.drag.is_some();
        if windows_open || !matches!(&self.phase, Phase::Playing(g) if g.world.as_ref().is_some_and(|w| w.player().is_some())) {
            self.pings.cancel();
        }
        let loaded = self.loaded.as_mut()?;
        let Loaded { renderer, data, .. } = &mut **loaded;
        let (_, h) = renderer.size();
        let Phase::Playing(game) = &self.phase else { return None };
        let world = game.world.as_ref()?;
        let me = world.player()?;
        let mut fire = None;
        let mut ability_at = None;
        let mut ability_release = None;
        let mut ping = None;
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
        let view_radius = [(0.0, 0.0), (vw, 0.0), (0.0, h as f64), (vw, h as f64)]
            .iter()
            .map(|(x, y)| (x - camera.cx).hypot(y - camera.cy) / scale)
            .fold(0.0, f64::max);
                // Firing: toward the mouse from where we stand on the screen (MapUserInput),
        // or toward --aim for scripted fire. With staff's /autoaim on (and only
        // then, for --aim auto too), at the nearest enemy, or the mouse if there's none.
        if wants_fire {
            let auto = game.auto_aim.then(|| nearest_enemy_angle(world, data)).flatten();
            fire = match (scripted_fire, script_aim) {
                (true, Some(screen_angle)) => Some(game.camera_angle + screen_angle),
                (true, None) => auto,
                _ if over_hud(mouse) => None,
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
        let aim_at = if touch_on {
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
                mini: panel.and_then(|p| p.minimap()),
                on_hud: &over_hud,
                s: lay.s,
                now,
            };
            ping = self.pings.update(&frame);
        }
        Some(Aims { camera, view_radius, fire, ability_at, ability_release, aim_at, ping })
    }

    /// The world, and what's drawn on it and at the top left.
    fn draw_world(&mut self, f: &Now, camera: &view::Camera) {
        let Now { now, lay, show, mouse, .. } = *f;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { renderer, sprites, data, redrawer, fonts, text, ground, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return };
        // low health: blood round the view, not once we've died
        if let Some(world) = &game.world {
            let stat = |id: u8| world.player().and_then(|p| p.stat_int(id)).unwrap_or(0);
            let (hp, max) = if game.dying.is_some() || game.grave.is_some() { (0, 0) } else { (stat(hud::stat::HP), stat(hud::stat::MAX_HP)) };
            game.low_hp.update(hp, max, now);
        }
        let game = &*game;
        let Some(world) = &game.world else { return };
        let conditions = world.player().map_or([0, 0], |p| p.conditions());
        let has = |e| bsk_world::condition::has(conditions, e);
        let hallucinating = has(bsk_world::condition::HALLUCINATING);
        let roof = view::roof(world, data, camera);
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
        let scene = view::Scene { sprites, data, world, camera: *camera, time: now, floaters: &game.floaters, bubbles: &game.bubbles, particles: &game.particles, show, hallucinating, roof, me_alpha, inset: None, glass: Some(&glass_draw), ignored: Some(&game.ignored) };
        prof::mark("pre-world");
        ground.crucible_sky.dawn = game.crucible.as_ref().map_or(0.0, |c| c.dawn(now));
        ground.crucible_sky.state = if world.background == arena::SKY_ARENA {
            game.arena_ring.sky(now)
        } else {
            game.crucible.as_ref().map(|c| c.sky(now)).unwrap_or((0, None, 0.0))
        };
        view::draw(&scene, renderer, redrawer, ground, fonts, text);
        game.petals.draw(camera, renderer, now);
        // the Arena's ring shifting (arena.rs): its runes, its light, its wave
        game.arena_ring.draw_world(camera, renderer, now);
        // and its pickups and powers (arenapowers.rs)
        game.arena_powers.draw_world(world, camera, renderer, now);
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
            Some(bsk_render::ScreenFilter::Blur(d / 4.0 * (camera.scale / view::TILE_PX) as f32))
        } else {
            None
        };
        renderer.world_done(filter);
        renderer.set_hurt(game.low_hp.look(lay.column()[0], camera.scale as f32, now));
        let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
        if let (None, Some(g)) = (&game.dying, &game.grave) {
            grave::draw_world(&mut ui, g, lay.camera_point(self.settings.centered(self.touch.on)), &lay, now);
        }
        self.signs.draw(&mut ui, world, camera);
        self.hall.draw(&mut ui, world, camera);
        monument::draw(&mut ui, world, camera, now);
        self.vault.draw_marker(&mut ui, world, camera, (lay.column()[0], lay.h));
        if f.walk.bag_preview {
            hud::draw_bag_previews(&mut ui, world, camera, lay.s);
        }
        game.pings.draw(&mut ui, camera, (lay.view_w(), lay.h), self.settings.pings_from, now);
        if let Some(me) = world.player() {
            game.guide.draw(&mut ui, camera, (me.x, me.y), &lay, now);
        }
        // The top left, down: the quest's health (and who hit it, near it), the
        // realm's events (only their count near the quest), then the boss history
        // and the keys.
        let mut y = hud::draw_quest(&mut ui, &lay, world, camera, game.quest, &game.dealt, game.quest_damage.as_ref());
        let near = hud::boss_showing(world, game.quest) && hud::quest_near(world, game.quest);
        match game.realm_events.as_ref() {
            Some(info) => {
                y = self.events.draw(&mut ui, &lay, y, near, world.player().map(|p| (p.x, p.y)), game.quest, info, mouse) + 4.0 * lay.s;
            }
            None => self.events.hide(),
        }
        // what we track in the realm: its box, and the way to it
        if game.tracker.state.is_some() && !game.haunting() {
            y = self.track.draw_box(&mut ui, &lay, y, world, &game.tracker, mouse) + 4.0 * lay.s;
            track::draw_way(&mut ui, &lay, world, camera, &game.tracker, now);
        } else {
            self.track.hide_box();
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
                    newcomer::draw_guide(&mut ui, &lay, world, camera, g, now);
                }
            }
            None => self.first_steps.hide(),
        }
        self.hud.history_y = hud::draw_history_and_keys(&mut ui, &lay, y, &game.keys, &game.boss_history, &self.hud, mouse);
        prof::mark("quest");
    }

    /// The panel, the chat and what stands over the world: gold and fame, the Arena's boxes, the
    /// touch controls, the status in the middle.
    fn draw_hud(&mut self, f: &Now, panel: Option<&hud::Panel>) {
        let Now { now, lay, mouse, .. } = *f;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { renderer, sprites, data, redrawer, fonts, text, .. } = &mut **loaded;
        let Phase::Playing(game) = &self.phase else { return };
        if let (Some(world), Some(p)) = (&game.world, panel) {
            let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
            let social = social(game, now);
            self.hud.nexus_key = if self.touch.on { String::new() } else { options::key_label(self.settings.key(options::Bind::Nexus)) };
            self.hud.quests_key = options::key_label(self.settings.key(options::Bind::Quests));
            self.hud.track_key = if self.touch.on { String::new() } else { options::key_label(self.settings.key(options::Bind::Track)) };
            self.hud.land = game.tracker.land_here();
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
                track::draw_minimap(&mut ui, lay.mini_s(), &mini, world, &game.tracker, mouse);
                events::draw_minimap_marks(&mut ui, lay.mini_s(), &mini, game.realm_events.as_ref(), mouse);
                events::draw_nexus_places(&mut ui, lay.mini_s(), &mini, &game.nexus_places, mouse);
                hud::draw_minimap_top(&mut ui, &lay, world, p, game.camera_angle, &mini, game.quest);
                game.pings.draw_minimap(&mut ui, &mini, lay.mini_s(), self.settings.pings_from, now);
            }
            prof::mark("panel");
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
        if open_window!(self).is_none() {
            track::draw_land(&mut ui, &lay, &game.tracker, now);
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
        if !game.haunting() && !game.status.is_empty() {
            let (_, h) = renderer.size();
            let style = text::Style { size: 18.0, bold: true, color: 0xFFFFFF };
            text.draw_centered(fonts, renderer, &game.status, lay.camera_point(true).0 as f32, h as f32 / 2.0 + 40.0, style);
        }
    }

    /// What we aimed done: shots, abilities and pings.
    fn act(&mut self, f: &Now, aims: Aims) {
        let now = f.now;
        let Aims { view_radius, mut fire, mut ability_at, mut ability_release, aim_at, mut ping, .. } = aims;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { data, .. } = &mut **loaded;
        let Phase::Playing(game) = &mut self.phase else { return };
        // the dying fire nothing; a ghost may still ping, for those it watches over
        if game.dying.is_some() {
            (fire, ability_at, ping) = (None, None, None);
        }
        if game.grave.is_some() {
            (fire, ability_at, ability_release) = (None, None, None);
        }
        game.want_view_radius(view_radius, now);
        // what we hold, for our death replay
        game.hold_keys(held_keys(f.walk.keys, fire.is_some(), f.ability_down || ability_at.is_some()), now);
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

    /// The windows over the game; the dragged item and tooltips go over everything.
    fn draw_windows(&mut self, f: &Now, panel: Option<&hud::Panel>, window_over: bool) {
        let Now { now, lay, show, mouse, .. } = *f;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { renderer, sprites, data, redrawer, fonts, text, .. } = &mut **loaded;
        let Phase::Playing(game) = &self.phase else { return };
        let (Some(world), Some(p)) = (&game.world, panel) else { return };
        let mut ui = hud::Ui { renderer: &mut *renderer, sprites, data, redrawer: &mut *redrawer, fonts, text: &mut *text };
        let social = social(game, now);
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
        self.track.draw(&mut ui, &lay, &game.tracker, mouse, now);
        self.glass.draw_big(&mut ui, &lay, show, &game.chat, world.player().and_then(|p| p.name()).unwrap_or(""), world.player(), mouse, now);
        if game.dying.is_none() {
            let below = self.quests.toasts_end(&lay);
            self.gold_sale.draw(&mut ui, &lay, below, now);
            let below = self.gold_sale.end(&lay, below);
            self.community.draw_banners(&mut ui, &lay, below, now);
            let button = self.hud.pass.map(|_| lay.pass_button(self.hud.in_vault));
            self.pass.draw_toasts(&mut ui, &lay, button, below, now);
        }
        if window_over {
            self.found_us.hide();
        } else {
            self.found_us.draw(&mut ui, &lay, mouse, now);
        }
        prof::mark("chat..windows");
        hud::draw_overlay(&mut ui, &lay, world, p, &self.hud, mouse);
        self.pings.draw(&mut ui, mouse, lay.s, now);
        prof::mark("overlay");
    }

    /// What goes over all of it: the crosshair, dying and the grave, a replay, the menus.
    fn draw_over(&mut self, f: &Now, panel: Option<&hud::Panel>, changelog: &ChangelogText) {
        let Now { now, lay, show, mouse, .. } = *f;
        let Some(loaded) = self.loaded.as_mut() else { return };
        let Loaded { renderer, sprites, data, redrawer, fonts, text, .. } = &mut **loaded;
        // The crosshair, over the world while nothing else has the mouse; the pointer hides
        // while it shows.
        let crosshair = self.settings.crosshair
            && matches!(&self.phase, Phase::Playing(g) if g.world.is_some() && !g.haunting())
            && !on_hud(&lay, panel, mouse)
            && open_window!(self).is_none()
            && !self.quests.on_toast(mouse)
            && !self.community.on_banner(mouse)
            && !self.gold_sale.on(mouse)
            && !self.found_us.on(mouse)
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
            self.changelog.draw(&mut ui, w as f32, h as f32, &changelog.0, version::VERSION, changelog.1.as_deref(), mouse);
        }
    }
}
