//! The browser's own keys. winit cancels every key press on the canvas, so the page's scrolling,
//! Tab and the browser's menu keys stay out of the game; but that also stops the clipboard keys
//! from making the page's paste, copy and cut events, and takes Ctrl+R, F5 and the like from the
//! player. Those few keys are handed back to the browser here; the game still sees them. The
//! middle button's autoscroll is kept off the game's canvas, where it pings.
//!
//! Phones and tablets: whether the screen is mainly touched, how many pixels to draw,
//! fullscreen and buzzing, and the phone's keyboard, which only opens for a page's own input: a
//! hidden one over the text box being typed in, its changes handed to the game as keys.

use std::cell::{Cell, RefCell};
use wasm_bindgen::closure::Closure;
use wasm_bindgen::JsCast;

thread_local! {
    // The keys the game's controls use (their `KeyboardEvent.code`s), which F5 and F12 give way to.
    static BOUND: RefCell<Vec<String>> = const { RefCell::new(Vec::new()) };
}

/// The keys the player's controls use, so a key bound in the game isn't also the browser's.
pub fn keys_in_use(keys: impl Iterator<Item = winit::keyboard::KeyCode>) {
    // winit's key codes are named after the page's.
    let keys = keys.map(|k| format!("{k:?}")).collect();
    BOUND.with(|b| *b.borrow_mut() = keys);
}

/// Whether the browser should still do what a key press does by itself.
fn browser_key(e: &web_sys::KeyboardEvent) -> bool {
    let code = e.code();
    let code = code.as_str();
    // Ctrl, or Cmd on a Mac; Ctrl with Alt is AltGr, which types.
    if (e.ctrl_key() || e.meta_key()) && !e.alt_key() {
        return match code {
            // the clipboard, through the page's copy, cut and paste events (textedit.rs)
            "KeyC" | "KeyX" | "KeyV" | "Insert" => true,
            // reload, a new tab or window, close, the address bar, switching tabs, zoom
            "KeyR" | "KeyT" | "KeyN" | "KeyW" | "KeyL" | "Tab" | "PageUp" | "PageDown" => true,
            "Equal" | "Minus" | "Digit0" | "NumpadAdd" | "NumpadSubtract" | "Numpad0" => true,
            // the developer tools
            "KeyI" | "KeyJ" => e.shift_key(),
            _ => false,
        };
    }
    match code {
        // paste and cut
        "Insert" | "Delete" => e.shift_key(),
        // reload and the developer tools, unless the controls use them
        "F5" | "F12" => !BOUND.with(|b| b.borrow().iter().any(|k| k == code)),
        _ => false,
    }
}

/// Watch key presses before winit does, and keep winit from cancelling the browser's keys.
pub fn listen() {
    let Some(window) = web_sys::window() else { return };
    let keep = js_sys::Function::new_no_args("");
    let on_key = Closure::<dyn FnMut(web_sys::KeyboardEvent)>::new(move |e: web_sys::KeyboardEvent| {
        if browser_key(&e) {
            // winit's canvas listener calls `event.preventDefault()`, which is looked up on the
            // event: this one does nothing, for this event only.
            let _ = js_sys::Reflect::set(&e, &"preventDefault".into(), &keep);
        }
    });
    // In the capture phase on the window, so it runs before the canvas's own listeners.
    let _ = window.add_event_listener_with_callback_and_bool("keydown", on_key.as_ref().unchecked_ref(), true);
    on_key.forget();
    // The middle button pings (pings.rs): on the game's canvas it mustn't start the browser's
    // autoscroll.
    let on_mouse = Closure::<dyn FnMut(web_sys::MouseEvent)>::new(move |e: web_sys::MouseEvent| {
        let on_canvas = e.target().and_then(|t| t.dyn_into::<web_sys::Element>().ok()).is_some_and(|el| el.tag_name().eq_ignore_ascii_case("canvas"));
        if e.button() == 1 && on_canvas {
            e.prevent_default();
        }
    });
    let _ = window.add_event_listener_with_callback_and_bool("mousedown", on_mouse.as_ref().unchecked_ref(), true);
    on_mouse.forget();
    keyboard_listen(&window);
}

// ---- Phones and tablets ----------------------------------------------------------------------

/// The screen is mainly touched: a phone or tablet (`(pointer: coarse)`).
pub fn coarse_pointer() -> bool {
    web_sys::window().and_then(|w| w.match_media("(pointer: coarse)").ok().flatten()).is_some_and(|m| m.matches())
}

/// The share of the window's pixels to draw: a phone's three or more pixels a CSS pixel cost
/// much and show little, so it draws two.
pub fn render_scale(scale_factor: f64) -> f64 {
    if coarse_pointer() && scale_factor > 2.0 {
        2.0 / scale_factor
    } else {
        1.0
    }
}

thread_local! {
    // The safe area's insets and when they were last read (ms): read a few times a second, not
    // every frame, as reading them asks the page to lay itself out.
    static SAFE: Cell<([f32; 4], f64)> = const { Cell::new(([0.0; 4], f64::NEG_INFINITY)) };
}

/// The screen's edges kept clear, in CSS pixels (left, top, right, bottom): a phone's notch,
/// rounded corners and home bar, as the page's `#safe` element is padded
/// (`env(safe-area-inset-*)`). The canvas fills the whole screen; the game keeps its HUD inside.
pub fn safe_insets() -> [f32; 4] {
    let now = js_sys::Date::now();
    let (last, at) = SAFE.with(|c| c.get());
    if now - at < 250.0 {
        return last;
    }
    let read = || -> Option<[f32; 4]> {
        let w = web_sys::window()?;
        let el = w.document()?.get_element_by_id("safe")?;
        let style = w.get_computed_style(&el).ok()??;
        let px = |side: &str| style.get_property_value(&format!("padding-{side}")).ok().and_then(|v| v.trim_end_matches("px").trim().parse::<f32>().ok()).unwrap_or(0.0).max(0.0);
        Some([px("left"), px("top"), px("right"), px("bottom")])
    };
    let insets = one_notch(read().unwrap_or([0.0; 4]), turned());
    SAFE.with(|c| c.set((insets, now)));
    insets
}

/// What's kept clear of the side away from the notch: its rounded corners.
const CORNER_PX: f32 = 16.0;

/// An iPhone held sideways keeps both sides as clear as the notch's, but the notch is on one of
/// them: the other keeps only its corners clear, giving the space to the bar and the world.
/// `turned`: how far the screen is turned (degrees, 90 the notch on the left), when known.
fn one_notch(mut i: [f32; 4], turned: Option<i32>) -> [f32; 4] {
    if i[0] > CORNER_PX && (i[0] - i[2]).abs() < 1.0 {
        match turned.map(|a| a.rem_euclid(360)) {
            Some(90) => i[2] = CORNER_PX,
            Some(270) => i[0] = CORNER_PX,
            _ => {}
        }
    }
    i
}

/// How far the screen is turned from upright (`screen.orientation.angle`, else Safari's older
/// `window.orientation`), looked up so a browser without either is no error.
fn turned() -> Option<i32> {
    use wasm_bindgen::JsValue;
    let w = web_sys::window()?;
    let get = |o: &JsValue, k: &str| js_sys::Reflect::get(o, &JsValue::from_str(k)).ok().filter(|v| !v.is_undefined() && !v.is_null());
    let screen = get(&w, "screen");
    let angle = screen.and_then(|s| get(&s, "orientation")).and_then(|o| get(&o, "angle")).or_else(|| get(&w, "orientation"));
    angle.and_then(|a| a.as_f64()).map(|a| a as i32)
}

/// Whether the page may go fullscreen (an iPhone's can't; installed to the home screen it
/// already is).
pub fn can_fullscreen() -> bool {
    web_sys::window().and_then(|w| w.document()).is_some_and(|d| d.fullscreen_enabled())
}

/// Fullscreen and back: the whole page (so the keyboard's input still shows), turned to
/// landscape where the browser lets it.
pub fn toggle_fullscreen() {
    let Some(doc) = web_sys::window().and_then(|w| w.document()) else { return };
    if doc.fullscreen_element().is_some() {
        doc.exit_fullscreen();
        return;
    }
    let Some(root) = doc.document_element() else { return };
    let _ = root.request_fullscreen();
    // screen.orientation.lock("landscape"), where there is one; refusals are quiet
    let lock = || -> Option<()> {
        let window = web_sys::window()?;
        let screen = js_sys::Reflect::get(&window, &"screen".into()).ok()?;
        let orientation = js_sys::Reflect::get(&screen, &"orientation".into()).ok()?;
        let lock = js_sys::Reflect::get(&orientation, &"lock".into()).ok()?.dyn_into::<js_sys::Function>().ok()?;
        let promise = lock.call1(&orientation, &"landscape".into()).ok()?.dyn_into::<js_sys::Promise>().ok()?;
        let quiet = Closure::<dyn FnMut(wasm_bindgen::JsValue)>::new(|_| {});
        let _ = promise.catch(&quiet);
        quiet.forget();
        Some(())
    };
    // after the page has gone fullscreen, which the lock needs
    let later = Closure::<dyn FnMut()>::new(move || {
        let _ = lock();
    });
    if let Some(w) = web_sys::window() {
        let _ = w.set_timeout_with_callback_and_timeout_and_arguments_0(later.as_ref().unchecked_ref(), 300);
    }
    later.forget();
}

/// A short buzz, where the phone has one (Android). Looked up rather than called through
/// `web_sys`: an iPhone's browsers have no `navigator.vibrate`, and the exception from calling it
/// ends the frame it's in, and with it every frame after.
pub fn vibrate(ms: u32) {
    let buzz = || -> Option<()> {
        let navigator = web_sys::window()?.navigator();
        let vibrate = js_sys::Reflect::get(&navigator, &"vibrate".into()).ok()?.dyn_into::<js_sys::Function>().ok()?;
        vibrate.call1(&navigator, &ms.into()).ok()?;
        Some(())
    };
    let _ = buzz();
}

/// What the phone's keyboard typed, for the game's keys.
#[derive(Clone, Debug, PartialEq)]
pub enum Typed {
    Text(String),
    /// Characters deleted before the cursor.
    Back(usize),
    Enter,
}

/// The hidden `<input>` the phone's keyboard types into: over the text box it's for, its value
/// the box's text, each change handed to the game as keys (`take_typed`).
#[derive(Default)]
struct Keyboard {
    input: Option<web_sys::HtmlInputElement>,
    /// The text boxes last drawn (`textedit::boxes`), and the input's value as the game has it.
    boxes: Vec<crate::textedit::boxes::TextBox>,
    value: String,
    /// The text box a finger last tapped: its place among `boxes`, and where the finger was
    /// (renderer pixels).
    tap: Option<(usize, (f32, f32))>,
    /// A box was being typed in last frame (the keyboard opens once as one appears).
    typing: bool,
    typed: Vec<Typed>,
}

thread_local! {
    static KEYBOARD: RefCell<Keyboard> = RefCell::new(Keyboard::default());
    // `take_focus` is moving the focus right now.
    static TAKING_FOCUS: Cell<bool> = const { Cell::new(false) };
}

/// What `a` became in `b`: characters deleted from `a`'s end, then the text added.
fn diff(a: &str, b: &str) -> (usize, String) {
    let same = a.chars().zip(b.chars()).take_while(|(x, y)| x == y).count();
    (a.chars().count() - same, b.chars().skip(same).collect())
}

/// The game's canvas, and renderer pixels a CSS pixel of it.
fn canvas() -> Option<(web_sys::HtmlCanvasElement, f64)> {
    let doc = web_sys::window()?.document()?;
    let canvas = doc.query_selector("canvas").ok()??.dyn_into::<web_sys::HtmlCanvasElement>().ok()?;
    let css = canvas.get_bounding_client_rect().width();
    let k = if css > 0.0 { canvas.width() as f64 / css } else { 1.0 };
    Some((canvas, k))
}

fn inside(r: [f32; 4], (x, y): (f32, f32)) -> bool {
    x >= r[0] && y >= r[1] && x < r[0] + r[2] && y < r[1] + r[3]
}

/// Set up the hidden input and its listeners.
fn keyboard_listen(window: &web_sys::Window) {
    let Some(doc) = window.document() else { return };
    let Some(input) = doc.create_element("input").ok().and_then(|e| e.dyn_into::<web_sys::HtmlInputElement>().ok()) else { return };
    input.set_type("text");
    for (k, v) in [("autocomplete", "off"), ("autocapitalize", "sentences"), ("spellcheck", "false"), ("enterkeyhint", "send"), ("aria-hidden", "true"), ("tabindex", "-1")] {
        let _ = input.set_attribute(k, v);
    }
    // there, but unseen and untouchable: taps go to the game under it; 16px keeps iOS from zooming
    let _ = input.set_attribute(
        "style",
        "position:fixed;left:0;top:0;width:1px;height:1px;opacity:0;border:0;padding:0;margin:0;font-size:16px;background:transparent;color:transparent;caret-color:transparent;pointer-events:none;z-index:1",
    );
    if let Some(body) = doc.body() {
        let _ = body.append_child(&input);
    }
    // each change, as keys
    let on_input = Closure::<dyn FnMut(web_sys::Event)>::new(move |_e: web_sys::Event| {
        KEYBOARD.with(|k| {
            let mut k = k.borrow_mut();
            let Some(value) = k.input.as_ref().map(|i| i.value()) else { return };
            let (back, add) = diff(&k.value, &value);
            if back > 0 {
                k.typed.push(Typed::Back(back));
            }
            if !add.is_empty() {
                k.typed.push(Typed::Text(add));
            }
            k.value = value;
        });
    });
    let _ = input.add_event_listener_with_callback("input", on_input.as_ref().unchecked_ref());
    on_input.forget();
    // Enter, and Backspace with nothing left to delete (no input event comes)
    let on_key = Closure::<dyn FnMut(web_sys::KeyboardEvent)>::new(move |e: web_sys::KeyboardEvent| {
        KEYBOARD.with(|k| {
            let mut k = k.borrow_mut();
            match e.key().as_str() {
                "Enter" => {
                    e.prevent_default();
                    k.typed.push(Typed::Enter);
                }
                "Backspace" if k.value.is_empty() => k.typed.push(Typed::Back(1)),
                _ => {}
            }
        });
    });
    let _ = input.add_event_listener_with_callback("keydown", on_key.as_ref().unchecked_ref());
    on_key.forget();
    // A finger lifted on a text box opens the keyboard: in the touch's own event, as iPhones
    // insist.
    let on_up = Closure::<dyn FnMut(web_sys::PointerEvent)>::new(move |e: web_sys::PointerEvent| {
        if e.pointer_type() != "touch" {
            return;
        }
        let Some((canvas, k)) = canvas() else { return };
        let rect = canvas.get_bounding_client_rect();
        let pos = (((e.client_x() as f64 - rect.left()) * k) as f32, ((e.client_y() as f64 - rect.top()) * k) as f32);
        KEYBOARD.with(|kb| {
            let mut kb = kb.borrow_mut();
            let Some(i) = kb.boxes.iter().position(|b| inside(b.rect, pos)) else {
                kb.tap = None;
                return;
            };
            let b = kb.boxes[i].clone();
            kb.tap = Some((i, pos));
            let Some(input) = kb.input.clone() else { return };
            place(&input, &b, &canvas, k);
            if input.value() != b.text {
                input.set_value(&b.text);
            }
            kb.value = b.text.clone();
            take_focus(&input);
        });
    });
    let _ = window.add_event_listener_with_callback_and_bool("pointerup", on_up.as_ref().unchecked_ref(), true);
    on_up.forget();
    KEYBOARD.with(|k| k.borrow_mut().input = Some(input));
}

/// Give the hidden input the focus, for the phone's keyboard.
fn take_focus(input: &web_sys::HtmlInputElement) {
    TAKING_FOCUS.with(|t| t.set(true));
    let _ = input.focus();
    TAKING_FOCUS.with(|t| t.set(false));
}

/// Whether the canvas lost the focus only to the keyboard's input: the game is still being
/// played, its fingers still down. The canvas's blur comes inside `take_focus`, with nothing
/// focused yet (so `KEYBOARD` is borrowed, and isn't asked), or after the frame that called it.
pub fn keyboard_took_focus() -> bool {
    TAKING_FOCUS.with(|t| t.get())
        || web_sys::window().and_then(|w| w.document()).and_then(|d| d.active_element()).is_some_and(|a| a.tag_name().eq_ignore_ascii_case("input"))
}

/// Put the input over a text box, as a password's or not.
fn place(input: &web_sys::HtmlInputElement, b: &crate::textedit::boxes::TextBox, canvas: &web_sys::HtmlCanvasElement, k: f64) {
    let rect = canvas.get_bounding_client_rect();
    let style = input.style();
    let _ = style.set_property("left", &format!("{}px", rect.left() + b.rect[0] as f64 / k));
    let _ = style.set_property("top", &format!("{}px", rect.top() + b.rect[1] as f64 / k));
    let _ = style.set_property("width", &format!("{}px", (b.rect[2] as f64 / k).max(1.0)));
    let _ = style.set_property("height", &format!("{}px", (b.rect[3] as f64 / k).max(1.0)));
    let kind = if b.masked { "password" } else { "text" };
    if input.type_() != kind {
        input.set_type(kind);
    }
}

/// What the keyboard typed since the last frame.
pub fn take_typed() -> Vec<Typed> {
    KEYBOARD.with(|k| std::mem::take(&mut k.borrow_mut().typed))
}

/// The frame's text boxes (`textedit::boxes::end_frame`), with touch play on or off: the
/// keyboard stays open over the box being typed in, or the one tapped, and closes when there's
/// none; its text follows the box's. Gives the box it's open over, and its place among them.
pub fn keyboard(touch: bool, boxes: Vec<crate::textedit::boxes::TextBox>) -> Option<(usize, crate::textedit::boxes::TextBox)> {
    KEYBOARD.with(|kb| {
        let mut kb = kb.borrow_mut();
        let input = kb.input.clone()?;
        let active = web_sys::window().and_then(|w| w.document()).and_then(|d| d.active_element()).is_some_and(|a| a == **input);
        let boxes = if touch { boxes } else { Vec::new() };
        let typing = boxes.iter().position(|b| b.typing);
        // typing just ended (a chat line sent, a prompt answered): the keyboard goes with it,
        // whatever was tapped to open it
        if kb.typing && typing.is_none() {
            kb.tap = None;
        }
        // the box tapped, wherever the keyboard opening has moved it
        kb.tap = kb.tap.and_then(|(i, at)| Some((crate::textedit::boxes::follow(&kb.boxes, &boxes, i, at)?, at)));
        let bound = typing.or(kb.tap.map(|(i, _)| i));
        let was_typing = kb.typing;
        kb.typing = typing.is_some();
        kb.boxes = boxes;
        let Some(i) = bound else {
            kb.tap = None;
            if active {
                let _ = input.blur();
            }
            return None;
        };
        let b = kb.boxes[i].clone();
        let (canvas, k) = canvas()?;
        place(&input, &b, &canvas, k);
        if kb.value != b.text {
            input.set_value(&b.text);
            kb.value = b.text.clone();
        }
        // a box just opened for typing: the keyboard with it (where a browser allows it outside
        // a touch; an iPhone opens it when the box is tapped)
        if !active && b.typing && !was_typing {
            take_focus(&input);
        }
        active.then_some((i, b))
    })
}
