//! The Realm Pass's looks round a player (`pass.rs` has the pass itself): the aura they wear (the
//! server's `AURA` stat, an id from `pass.json`) and the effects of its hand-drawn skins (a skin
//! whose XML has `<PassSkin>`, or an Armoire skin's `<SkinLook>`, by its look). Everything here is drawn afresh each frame from the
//! time, glowing, like the Father's ward (`ward.rs`): a part on the ground under the player
//! (`ground`, with the shadows) and a part in the air round them (`air`, over the objects). Only
//! the footprints and trails need memory (`Trails`). The pass's own are soft light, with the pets'
//! brushes (`petfx.rs`); what circles a player passes behind them (`ground`) and in front (`air`).
//!
//! - Snowfall: snowflakes drifting down round you, one of light turning under you.
//! - Frostcrown: six shards of ice wheeling round you over a turning rune circle, frost rising.
//! - Cinders: embers rising off you, coals flaring round your feet.
//! - Emberheart: a ring of flame round your feet, three wisps of fire circling you, sparks.
//! - Stardust: slim stars blooming and fading round you, dust winding round your feet.
//! - Constellation: seven stars wheeling round you, light running along the lines between them,
//!   over a chart of the sky; a shooting star now and then.
//! - The Frostcrown Archmage: a frost rune turning under him, motes spiralling up, his crown
//!   catching the light, ice crystals growing in his footsteps.
//! - The Winterguard: frost mist rolling round his feet, a flurry blowing round him, his breath
//!   steaming, snowflakes frozen into his footprints.
//! - The Aurora Ranger: the northern lights rippling over her head and hanging along the way she
//!   ran, motes of them drifting.
//!
//! Emberwake's skins (tools/pass_skins/emberwake.py):
//! - The Cinderblade Ronin: his blade's heat shimmering up beside him, a line of fire left where he
//!   ran, his eyes' glow.
//! - The Slagborn Knight: the ground cracking with lava under him, his steps cooling behind him,
//!   smoke off his shoulders.
//! - Pyreheart: his heart beating light through his coat, his hair throwing off sparks.
//! - The Phoenix Reborn: wings of fire opening and folding behind them, feathers burning away as
//!   they fall, a ring of flame on the ground.
//!
//! Starfall's skins (tools/pass_skins/starfall.py):
//! - The Stargazer: an astrolabe of gold rings turning under them, three planets circling.
//! - Voidstep: themself left behind as stardust where they ran, the dark drawn in at their feet.
//! - The Moonlit Huntress: a crescent moon over her, moonlight pooled under her, beams falling.
//! - The Living Constellation: a wheel of joined stars behind it, a galaxy turning under it, and
//!   a star now and then falling past.
//!
//! The Druid's skins from the Armoire (`<SkinLook>`, tools/draw_druid.py), each one quiet thing:
//! - The Deepwater Oracle: bubbles rising round them, a ripple spreading under their feet.
//! - The Autumn Warden: a leaf now and then falling from the antlers, swaying down.
//! - The Moonbloom Druid: a pool of moonlight under them, motes of it drifting up.
//! - The Mosshide Hermit: three fireflies wandering round them, blinking.
//! - The Archdruid: its eyes glowing in the skull, leaves circling slowly round it, and
//!   grass springing up in its footsteps.
//!
//! The Monk's skins from the Armoire (`<SkinLook>`, tools/draw_monk.py):
//! - The Iron Lotus: a lotus of light turning under them, petals drifting down round them.
//! - The Stormfist Disciple: lightning jumping between their fists, sparks crackling off them.
//! - The Ember Fist: flames licking up from their fists, embers rising, a warm glow underfoot.
//! - The Jade Wanderer: mist curling round their feet, bamboo leaves drifting past.
//! - The Celestial Grandmaster: golden beads circling behind its head, its eyes glowing sky
//!   blue, its palms glowing, golden lotuses blooming in its steps.
//! - The Thousand-Palm Avatar: a wheel of golden palms turning behind it, its third eye's light,
//!   chi rising off its raised hands, a wheel of light turning under its feet.
//!
//! The King's skins from the Armoire (`<SkinLook>`, tools/draw_king.py), each a quiet thing:
//! - The Sun Pharaoh: a warm glow under their feet, sand drifting past on the wind.
//! - The Frost Sovereign: a faint ring of frost under them, a few flakes of snow falling.
//! - The Usurper: a crimson shadow under them, smoke curling up, their red eyes smouldering.
//! - The Hollow King: a cold mist low round the empty armour, its eyes burning blue in the helm.
//! - The Eclipse King: the black sun's corona breathing round the emblem on its chest, motes of
//!   light drawn into it, a thin ring of the same light on the ground.
//!
//! The Sharklord's skins from the Armoire (`<SkinLook>`, tools/draw_sharklord.py):
//! - The Hammerhead: rings of its sense pulsing out over the ground.
//! - The Tiger Shark: a rust glow under it, bubbles rising off it.
//! - The Lanternshark: the deep's blue light under it, its spots glowing on and off, motes of
//!   light drifting up.
//! - The Whale Shark: calm water and a ring of foam under it, three little pilot fish circling.
//! - The Megalodon: dark water churning under it, a great fin's shadow circling through it, and
//!   bubbles rising.
//!
//! The Vaelith's skins from the Armoire (`<SkinLook>`, tools/draw_vaelith.py), each a quiet thing:
//! - The Dawn Herald: a warm glow under her, motes of dawn light drifting up round her.
//! - Ravenwing: a dark shadow under it, a black feather now and then drifting down, swaying.
//! - The Storm Valkyrie: a faint ring of storm light under her, a spark now and then jumping off
//!   her helm's wings.
//! - The Hollow Seraph: a violet glow under it, motes of violet drawn into the dark of its hood,
//!   its one eye's light.
//! - The Apex Sovereign: a ring of gold light on the ground, embers rising off her wingtips.
//!
//! The Summoner's skins from the Armoire (`<SkinLook>`, tools/draw_summoner_skins.py):
//! - The Ashen Acolyte: a faint ember glow under them, flakes of ash and an ember now and then
//!   drifting up off them.
//! - The Pactbinder: a summoning circle of runes turning slowly under him, two bound wisps
//!   circling him on their chains, the sigil on his chest pulsing.
//!
//! The Bard's skins from the Armoire (`<SkinLook>`, tools/draw_bard.py), each a quiet thing:
//! - The Rose Minstrel: a rosy glow under them, a petal now and then drifting down.
//! - The Harlequin: a scrap of red or white confetti now and then tumbling down round them.
//! - The Skald: a hearth's warm light under them, sparks rising as off a fire in the hall.
//! - The Phantom Virtuoso: a pale mist under it, two candle flames floating at its shoulders.
//! - The Grand Maestro: the staff's five lines in gold on the ground, a note riding them round,
//!   and the tip of his lyre-bow glinting as he keeps time.
//!
//! The Blademaster's skins from the Armoire (`<SkinLook>`, tools/draw_blademaster.py), each a quiet thing:
//! - The Straw Hat Wanderer: a breeze round them, a leaf now and then blown by on it.
//! - The Oni Duelist: a dull red glow under them, dark smoke curling off it.
//! - The Snow Fox: a cold light underfoot, two little foxfires circling.
//! - The Viper: a green glow, a drop of venom now and then falling and spreading where it lands.
//! - The Asura of a Thousand Cuts: three pale blades floating behind him, stirring one after
//!   another, over a thin crimson ring.
//!
//! The Palemaster's skins from the Armoire (`<SkinLook>`, tools/draw_palemaster.py):
//! - The Plague Physician: green fumes curling up from under the robe.
//! - The Pale Bride: a cold light under her, rose petals falling.
//! - The Old Gravedigger: the lantern's warm light pooled on the ground, flickering.
//! - The Moonmoth Priest: silver dust shaken off its wings, a little moth circling.
//! - The Soulreaver: a green fire in a cracked ring under it, three souls circling with their tails
//!   behind them, more rising out of the ground, its eyes burning.
//!
//! The First White Star (the Paladin's, given to the first white star, tools/draw_white_star_skin.py):
//! the white star turning on the ground under him in a ring of gold on pale light, small stars
//! rising off him, and stars left glinting where he stepped.

use crate::petfx::{bell, blob, orb, star, stroke, wings, FLAME};
use bsk_render::{Renderer, Tint};
use std::collections::{HashMap, VecDeque};
use std::f32::consts::{PI, TAU};

pub const SNOWFALL: u8 = 1;
pub const FROSTCROWN: u8 = 2;
pub const CINDERS: u8 = 3;
pub const EMBERHEART: u8 = 4;
pub const STARDUST: u8 = 5;
pub const CONSTELLATION: u8 = 6;
/// The highest aura drawn (a newer server's other ids show nothing).
pub const LAST: u8 = 6;

/// A skin's effects, by its `<PassSkin>` or `<SkinLook>` look.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum SkinLook {
    Archmage,
    Winterguard,
    Aurora,
    Ronin,
    Slagborn,
    Pyreheart,
    Phoenix,
    Stargazer,
    Voidstep,
    Moonlit,
    Constellation,
    Oracle,
    Warden,
    Moonbloom,
    Hermit,
    Archdruid,
    Lotus,
    Storm,
    Ember,
    Jade,
    Grandmaster,
    Avatar,
    Pharaoh,
    Frost,
    Usurper,
    Hollow,
    Eclipse,
    Hammerhead,
    Tiger,
    Lantern,
    Whale,
    Megalodon,
    Herald,
    Raven,
    Valkyrie,
    Seraph,
    Sovereign,
    Ashen,
    Pactbinder,
    Minstrel,
    Harlequin,
    Skald,
    Phantom,
    Maestro,
    Breeze,
    Oni,
    Kitsune,
    Viper,
    Asura,
    Plague,
    Bride,
    Gravedigger,
    Moonmoth,
    Soulreaver,
    WhiteStar,
}

impl SkinLook {
    pub fn named(s: &str) -> Option<Self> {
        Some(match s.trim() {
            "archmage" => SkinLook::Archmage,
            "winterguard" => SkinLook::Winterguard,
            "aurora" => SkinLook::Aurora,
            "ronin" => SkinLook::Ronin,
            "slagborn" => SkinLook::Slagborn,
            "pyreheart" => SkinLook::Pyreheart,
            "phoenix" => SkinLook::Phoenix,
            "stargazer" => SkinLook::Stargazer,
            "voidstep" => SkinLook::Voidstep,
            "moonlit" => SkinLook::Moonlit,
            "constellation" => SkinLook::Constellation,
            "oracle" => SkinLook::Oracle,
            "warden" => SkinLook::Warden,
            "moonbloom" => SkinLook::Moonbloom,
            "hermit" => SkinLook::Hermit,
            "archdruid" => SkinLook::Archdruid,
            "lotus" => SkinLook::Lotus,
            "storm" => SkinLook::Storm,
            "ember" => SkinLook::Ember,
            "jade" => SkinLook::Jade,
            "grandmaster" => SkinLook::Grandmaster,
            "avatar" => SkinLook::Avatar,
            "pharaoh" => SkinLook::Pharaoh,
            "frost" => SkinLook::Frost,
            "usurper" => SkinLook::Usurper,
            "hollow" => SkinLook::Hollow,
            "eclipse" => SkinLook::Eclipse,
            "hammerhead" => SkinLook::Hammerhead,
            "tiger" => SkinLook::Tiger,
            "lantern" => SkinLook::Lantern,
            "whale" => SkinLook::Whale,
            "megalodon" => SkinLook::Megalodon,
            "herald" => SkinLook::Herald,
            "raven" => SkinLook::Raven,
            "valkyrie" => SkinLook::Valkyrie,
            "seraph" => SkinLook::Seraph,
            "sovereign" => SkinLook::Sovereign,
            "ashen" => SkinLook::Ashen,
            "pactbinder" => SkinLook::Pactbinder,
            "minstrel" => SkinLook::Minstrel,
            "harlequin" => SkinLook::Harlequin,
            "skald" => SkinLook::Skald,
            "phantom" => SkinLook::Phantom,
            "maestro" => SkinLook::Maestro,
            "breeze" => SkinLook::Breeze,
            "oni" => SkinLook::Oni,
            "kitsune" => SkinLook::Kitsune,
            "viper" => SkinLook::Viper,
            "asura" => SkinLook::Asura,
            "plague" => SkinLook::Plague,
            "bride" => SkinLook::Bride,
            "gravedigger" => SkinLook::Gravedigger,
            "moonmoth" => SkinLook::Moonmoth,
            "soulreaver" => SkinLook::Soulreaver,
            "whitestar" => SkinLook::WhiteStar,
            _ => return None,
        })
    }

    /// A 16-pixel skin's (drawn at half its size to stand as tall as the 8-pixel classes).
    pub fn sixteen(self) -> bool {
        !matches!(
            self,
            SkinLook::Oracle
                | SkinLook::Warden
                | SkinLook::Moonbloom
                | SkinLook::Hermit
                | SkinLook::Lotus
                | SkinLook::Storm
                | SkinLook::Ember
                | SkinLook::Jade
                | SkinLook::Pharaoh
                | SkinLook::Frost
                | SkinLook::Usurper
                | SkinLook::Hollow
                | SkinLook::Hammerhead
                | SkinLook::Tiger
                | SkinLook::Lantern
                | SkinLook::Whale
                | SkinLook::Herald
                | SkinLook::Raven
                | SkinLook::Valkyrie
                | SkinLook::Seraph
                | SkinLook::Ashen
                | SkinLook::Minstrel
                | SkinLook::Harlequin
                | SkinLook::Skald
                | SkinLook::Phantom
                | SkinLook::Breeze
                | SkinLook::Oni
                | SkinLook::Kitsune
                | SkinLook::Viper
                | SkinLook::Plague
                | SkinLook::Bride
                | SkinLook::Gravedigger
                | SkinLook::Moonmoth
        )
    }
}

/// Someone to draw round: where their feet are on the screen, a tile's size in pixels there,
/// how big they are drawn (1 at size 100), their aura and skin, how opaque.
#[derive(Clone, Copy, Debug)]
pub struct Wearer {
    pub id: i32,
    pub x: f32,
    pub y: f32,
    pub tile: f32,
    pub size: f32,
    pub aura: u8,
    pub skin: Option<SkinLook>,
    pub alpha: f32,
}

/// The marks a wearer leaves behind (footprints, a trail of light), in world tiles, with when.
#[derive(Default)]
pub struct Trails {
    by: HashMap<i32, Trail>,
}

#[derive(Default)]
struct Trail {
    last: Option<(f64, f64)>,
    marks: VecDeque<(f64, f64, i32, bool)>,
    seen: i32,
    left_foot: bool,
}

/// How long a footprint or trail mark lasts, ms, and how far apart they're left, tiles.
const MARK_MS: i32 = 1800;
const STEP: f64 = 0.38;

impl Trails {
    /// A wearer at (x, y) now: a new mark once they've moved a step.
    pub fn walk(&mut self, id: i32, x: f64, y: f64, now: i32) {
        let t = self.by.entry(id).or_default();
        t.seen = now;
        match t.last {
            Some((lx, ly)) if (x - lx).hypot(y - ly) < STEP => {}
            Some((lx, ly)) if (x - lx).hypot(y - ly) > 3.0 => t.last = Some((x, y)),
            _ => {
                if t.last.is_some() {
                    t.left_foot = !t.left_foot;
                    t.marks.push_back((x, y, now, t.left_foot));
                    if t.marks.len() > 24 {
                        t.marks.pop_front();
                    }
                }
                t.last = Some((x, y));
            }
        }
        t.marks.retain(|m| now - m.2 < MARK_MS);
    }

    /// Forgets those not seen for a while.
    pub fn prune(&mut self, now: i32) {
        self.by.retain(|_, t| now - t.seen < 5000);
    }

    /// A wearer's marks: where, how old (0 to 1), and which foot.
    pub(crate) fn marks(&self, id: i32, now: i32) -> Vec<(f64, f64, f32, bool)> {
        self.by.get(&id).map_or_else(Vec::new, |t| {
            t.marks.iter().map(|&(x, y, at, foot)| (x, y, ((now - at) as f32 / MARK_MS as f32).clamp(0.0, 1.0), foot)).collect()
        })
    }
}

/// A tile's size in pixels at `k` 1 (`view.rs`'s `TILE_PX`).
pub const TILE: f32 = 50.0;

/// A number in 0..1 from two, the same each time.
pub(crate) fn h(a: u32, b: u32) -> f32 {
    let mut x = a.wrapping_mul(0x9E37_79B1) ^ b.wrapping_mul(0x85EB_CA77);
    x ^= x >> 15;
    x = x.wrapping_mul(0x2C1B_3C6D);
    x ^= x >> 12;
    (x & 0xFFFF) as f32 / 65536.0
}

/// Where a repeating particle `i` of `n` is in its life of `period` ms: (0..1 through it, which
/// life it's on).
pub(crate) fn cycle(now: i32, i: u32, period: i32) -> (f32, u32) {
    let t = now as i64 + (i as i64 * 7919) % period as i64;
    ((t.rem_euclid(period as i64)) as f32 / period as f32, (t.div_euclid(period as i64)) as u32)
}

pub(crate) fn mix(a: u32, b: u32, t: f32) -> u32 {
    let t = t.clamp(0.0, 1.0);
    let ch = |s: u32| -> u32 {
        let (x, y) = (((a >> s) & 0xFF) as f32, ((b >> s) & 0xFF) as f32);
        ((x + (y - x) * t).round() as u32) << s
    };
    ch(16) | ch(8) | ch(0)
}

/// Through a list of colours, 0 the first and 1 the last.
pub(crate) fn ramp(colors: &[u32], t: f32) -> u32 {
    let t = t.clamp(0.0, 1.0) * (colors.len() - 1) as f32;
    let i = (t.floor() as usize).min(colors.len() - 2);
    mix(colors[i], colors[i + 1], t - i as f32)
}

pub(crate) struct Pen<'a> {
    pub(crate) r: &'a mut Renderer,
    pub(crate) alpha: f32,
}

impl Pen<'_> {
    pub(crate) fn tri(&mut self, pts: [[f32; 2]; 3], rgb: u32, a: f32) {
        let a = a * self.alpha;
        if a > 0.004 {
            let white = self.r.white();
            self.r.triangle(white, pts, [[0.5, 0.5]; 3], Tint::color(rgb, a.min(1.0)));
        }
    }

    /// A square dot.
    pub(crate) fn dot(&mut self, x: f32, y: f32, size: f32, rgb: u32, a: f32) {
        let a = a * self.alpha;
        if a > 0.004 && size > 0.2 {
            self.r.fill(x - size / 2.0, y - size / 2.0, size, size, rgb, a.min(1.0));
        }
    }

    /// A twinkle: a plus of light, its arms `len` long, a bright heart.
    pub(crate) fn twinkle(&mut self, x: f32, y: f32, len: f32, rgb: u32, a: f32) {
        let t = (len * 0.22).max(1.0);
        let a = a * self.alpha;
        if a <= 0.004 || len < 0.5 {
            return;
        }
        self.r.fill(x - len, y - t / 2.0, 2.0 * len, t, rgb, (a * 0.8).min(1.0));
        self.r.fill(x - t / 2.0, y - len, t, 2.0 * len, rgb, (a * 0.8).min(1.0));
        self.r.fill(x - t, y - t, 2.0 * t, 2.0 * t, 0xFFFFFF, a.min(1.0));
    }

    /// A soft glow: brightest in the middle, nothing at the edge (an ellipse).
    pub(crate) fn glow(&mut self, x: f32, y: f32, rx: f32, ry: f32, rgb: u32, a: f32) {
        let a = a * self.alpha;
        if a <= 0.004 {
            return;
        }
        let white = self.r.white();
        let mid = Tint::color(rgb, a.min(1.0)).mul;
        let edge = Tint::color(rgb, 0.0).mul;
        const N: usize = 20;
        for i in 0..N {
            let (a0, a1) = (i as f32 * TAU / N as f32, (i + 1) as f32 * TAU / N as f32);
            let p0 = [x + rx * a0.cos(), y + ry * a0.sin()];
            let p1 = [x + rx * a1.cos(), y + ry * a1.sin()];
            self.r.triangle_colors(white, [[x, y], p0, p1], [[0.5, 0.5]; 3], [mid, edge, edge]);
        }
    }

    /// An ellipse's band, from `k0` to `k1` of its radii, from angle `from` to `to`.
    #[allow(clippy::too_many_arguments)]
    pub(crate) fn band(&mut self, x: f32, y: f32, rx: f32, ry: f32, k0: f32, k1: f32, from: f32, to: f32, rgb: u32, a: f32) {
        let n = (((to - from).abs() / TAU) * 32.0).ceil().max(2.0) as usize;
        let at = |ang: f32, k: f32| [x + rx * k * ang.cos(), y + ry * k * ang.sin()];
        for i in 0..n {
            let a0 = from + (to - from) * i as f32 / n as f32;
            let a1 = from + (to - from) * (i + 1) as f32 / n as f32;
            self.tri([at(a0, k0), at(a0, k1), at(a1, k1)], rgb, a);
            self.tri([at(a0, k0), at(a1, k1), at(a1, k0)], rgb, a);
        }
    }

    /// A five-pointed star `r` across from its middle, `flat` as high as it is wide (1 upright,
    /// less lying on the ground), turned by `turn`.
    pub(crate) fn star(&mut self, x: f32, y: f32, r: f32, flat: f32, turn: f32, rgb: u32, a: f32) {
        let at = |i: usize| {
            let k = if i % 2 == 0 { r } else { r * 0.42 };
            let ang = turn - PI / 2.0 + i as f32 * PI / 5.0;
            [x + k * ang.cos(), y + flat * k * ang.sin()]
        };
        for i in 0..10 {
            self.tri([[x, y], at(i), at(i + 1)], rgb, a);
        }
    }

    /// A diamond (an ice shard), `w` wide and `ht` tall, tilted by `tilt`.
    #[allow(clippy::too_many_arguments)]
    pub(crate) fn diamond(&mut self, x: f32, y: f32, w: f32, ht: f32, tilt: f32, rgb: u32, light: u32, a: f32) {
        let (s, c) = tilt.sin_cos();
        let p = |dx: f32, dy: f32| [x + dx * c - dy * s, y + dx * s + dy * c];
        let (top, bot, l, r) = (p(0.0, -ht / 2.0), p(0.0, ht / 2.0), p(-w / 2.0, 0.0), p(w / 2.0, 0.0));
        self.tri([top, l, bot], rgb, a);
        self.tri([top, r, bot], light, a);
    }

    /// A line of light from one point to another, `w` thick.
    pub(crate) fn line(&mut self, a: [f32; 2], b: [f32; 2], w: f32, rgb: u32, al: f32) {
        let (dx, dy) = (b[0] - a[0], b[1] - a[1]);
        let len = (dx * dx + dy * dy).sqrt().max(0.001);
        let (nx, ny) = (-dy / len * w / 2.0, dx / len * w / 2.0);
        let q = [[a[0] + nx, a[1] + ny], [b[0] + nx, b[1] + ny], [b[0] - nx, b[1] - ny], [a[0] - nx, a[1] - ny]];
        self.tri([q[0], q[1], q[2]], rgb, al);
        self.tri([q[0], q[2], q[3]], rgb, al);
    }

    /// A strip of light standing up from (x, y), `ht` tall, fading out at the top.
    pub(crate) fn curtain(&mut self, x: f32, y: f32, w: f32, ht: f32, rgb: u32, a: f32) {
        let a = a * self.alpha;
        if a <= 0.004 {
            return;
        }
        let white = self.r.white();
        let lo = Tint::color(rgb, a.min(1.0)).mul;
        let hi = Tint::color(rgb, 0.0).mul;
        let (l, r, top) = (x - w / 2.0, x + w / 2.0, y - ht);
        self.r.triangle_colors(white, [[l, y], [r, y], [r, top]], [[0.5, 0.5]; 3], [lo, lo, hi]);
        self.r.triangle_colors(white, [[l, y], [r, top], [l, top]], [[0.5, 0.5]; 3], [lo, hi, hi]);
    }
}

pub(crate) const FIRE: [u32; 4] = [0xFFF2A0, 0xFFB040, 0xFF6020, 0xB02010];
pub(crate) const STARS: [u32; 3] = [0xFFFFFF, 0xE6D8FF, 0xFFE9A8];
pub(crate) const VIOLET: u32 = 0xB89BFF;
const AURORA: [u32; 4] = [0x6EF0BA, 0x30AA96, 0x7FA0FF, 0xA478F0];

/// A pool of night on the ground, deep to near its edge: pale light over it shows on any floor.
fn night(p: &mut Pen, x: f32, y: f32, r: f32, rgb: u32, a: f32) {
    p.glow(x, y, r, 0.43 * r, rgb, a);
    p.glow(x, y, 0.8 * r, 0.34 * r, rgb, 0.6 * a);
}

const ICE: u32 = 0xBFE8FF;
const ICE_DEEP: u32 = 0x4E9CF0;

/// A mote of light, `size` across (soft, where a square was).
fn mote(p: &mut Pen, x: f32, y: f32, size: f32, rgb: u32, a: f32) {
    orb(p, x, y, size * 0.5, rgb, a);
}

/// A slim star catching the light, about as big as a `twinkle` of this `len`.
fn glint(p: &mut Pen, x: f32, y: f32, len: f32, rgb: u32, a: f32) {
    star(p, x, y, len * 1.5, rgb, a);
}

/// A snowflake: six arms with two pairs of barbs each. `flat` as high as it's wide (1 upright).
fn flake(p: &mut Pen, x: f32, y: f32, r: f32, flat: f32, turn: f32, rgb: u32, a: f32) {
    if r < 1.0 {
        return;
    }
    let w = (0.09 * r).max(0.9);
    let at = |d: f32, ang: f32| [x + d * ang.cos(), y + flat * d * ang.sin()];
    for i in 0..6 {
        let ang = turn + i as f32 * TAU / 6.0;
        p.line([x, y], at(r, ang), w, rgb, a);
        for (from, to, off) in [(0.42, 0.68, 0.3), (0.68, 0.9, 0.19)] {
            p.line(at(from * r, ang), at(to * r, ang + off), 0.8 * w, rgb, 0.85 * a);
            p.line(at(from * r, ang), at(to * r, ang - off), 0.8 * w, rgb, 0.85 * a);
        }
    }
}

/// A crystal of ice standing at (x, y), its middle: two faces, a bright ridge, a light behind it.
fn crystal(p: &mut Pen, x: f32, y: f32, w: f32, ht: f32, tilt: f32, a: f32) {
    let (s, c) = tilt.sin_cos();
    let at = |dx: f32, dy: f32| [x + dx * c - dy * s, y + dx * s + dy * c];
    blob(p, x, y, 0.75 * ht, 0.75 * ht, 0x7CC8FF, 0.4 * a);
    let (top, bot) = (at(0.1 * w, -0.5 * ht), at(-0.05 * w, 0.5 * ht));
    let (l, r, m) = (at(-0.5 * w, -0.12 * ht), at(0.5 * w, -0.2 * ht), at(-0.1 * w, -0.08 * ht));
    p.tri([top, l, m], 0xD6F4FF, a);
    p.tri([bot, l, m], 0x86CCFF, a);
    p.tri([top, r, m], 0x6AB8FA, a);
    p.tri([bot, r, m], 0x3C86DC, a);
    p.line(top, m, (0.12 * w).max(0.8), 0xFFFFFF, a);
}

/// A tongue of flame standing on (x, y), `half` its width at the root's middle and `ht` tall, its
/// tip leaning `lean` across: soft all round, white-gold within.
fn flame(p: &mut Pen, x: f32, y: f32, half: f32, ht: f32, lean: f32, a: f32) {
    let a = (a * p.alpha).min(1.0);
    if a <= 0.004 || ht < 1.0 {
        return;
    }
    let white = p.r.white();
    for (k, rgb, al) in [(1.0, 0xF0502A, 0.75), (0.72, 0xFF9A3A, 0.85), (0.42, 0xFFF0B0, 0.95)] {
        let (w, h) = (1.5 * half * k, ht * k);
        let mid = Tint::color(rgb, a * al).mul;
        let edge = Tint::color(rgb, 0.0).mul;
        let heart = [x + 0.12 * lean * k, y - 0.28 * h];
        const N: usize = 7;
        for side in [-1.0f32, 1.0] {
            let at = |i: usize| {
                let u = i as f32 / N as f32;
                // broad low down, drawn in to a point
                let wide = w * (PI * (0.12 + 0.88 * u).powf(0.6)).sin().max(0.0);
                [x + side * wide + lean * k * u * u, y + 0.08 * h - 1.08 * h * u]
            };
            for i in 0..N {
                p.r.triangle_colors(white, [heart, at(i), at(i + 1)], [[0.5, 0.5]; 3], [mid, edge, edge]);
            }
        }
    }
}

/// A hanging curtain of light along `hung`: each its foot, height, colour and how strong. Bright
/// near its foot, gone at its top.
fn veil(p: &mut Pen, hung: &[([f32; 2], f32, u32, f32)]) {
    let white = p.r.white();
    for m in hung.windows(2) {
        let ((a, ta, ca, sa), (b, tb, cb, sb)) = (m[0], m[1]);
        if (a[0] - b[0]).hypot(a[1] - b[1]) > 4.0 * ta.max(tb) {
            continue;
        }
        // from just under its foot, up: how high, and how bright there
        let rows = [(-0.12, 0.0), (0.06, 1.0), (0.42, 0.5), (1.0, 0.0)];
        for r in rows.windows(2) {
            let ((h0, l0), (h1, l1)) = (r[0], r[1]);
            let at = |q: [f32; 2], tall: f32, up: f32| [q[0], q[1] - tall * up];
            let col = |c: u32, s: f32, l: f32| Tint::color(c, (s * l * p.alpha).clamp(0.0, 1.0)).mul;
            let (a0, a1, b0, b1) = (at(a, ta, h0), at(a, ta, h1), at(b, tb, h0), at(b, tb, h1));
            let (ka0, ka1, kb0, kb1) = (col(ca, sa, l0), col(ca, sa, l1), col(cb, sb, l0), col(cb, sb, l1));
            p.r.triangle_colors(white, [a0, b0, b1], [[0.5, 0.5]; 3], [ka0, kb0, kb1]);
            p.r.triangle_colors(white, [a0, b1, a1], [[0.5, 0.5]; 3], [ka0, kb1, ka1]);
        }
    }
}

/// Frostcrown's six shards wheeling round them: those on the far side (`front` false, drawn with
/// the ground, behind them) or the near side.
fn shards(p: &mut Pen, x: f32, y: f32, t: f32, ms: f32, front: bool) {
    for i in 0..6 {
        let a = ms * 0.0009 + i as f32 * TAU / 6.0;
        let depth = a.sin();
        if (depth >= 0.0) != front {
            continue;
        }
        let at = |b: f32| [x + 0.72 * t * b.cos(), y - 0.58 * t + 0.2 * t * b.sin() + 0.04 * t * (ms * 0.0025 + i as f32).sin()];
        let lit = 0.75 + 0.25 * depth;
        for k in 1..7 {
            let q = at(a - k as f32 * 0.075);
            let fade = 1.0 - k as f32 / 7.0;
            blob(p, q[0], q[1], 0.09 * t * fade, 0.09 * t * fade, 0x8FD0FF, 0.35 * lit * fade);
        }
        let q = at(a);
        let size = 1.0 + 0.15 * depth;
        crystal(p, q[0], q[1], 0.13 * t * size, 0.36 * t * size, 0.18 * a.cos(), lit);
        // each in turn catching the light
        let g = (ms * 0.0016 - i as f32 * TAU / 6.0).sin();
        if front && g > 0.9 {
            let k = (g - 0.9) / 0.1;
            star(p, q[0], q[1] - 0.14 * t, 0.15 * t * k, ICE, k);
        }
    }
}

/// A ring of flame round their feet, its far half (`front` false) behind them.
fn fire_ring(p: &mut Pen, x: f32, y: f32, t: f32, ms: f32, front: bool) {
    const N: usize = 20;
    for i in 0..N {
        let a = i as f32 * TAU / N as f32 + ms * 0.00035;
        if (a.sin() >= 0.0) != front {
            continue;
        }
        let k = i as f32;
        let tall = (0.27 + 0.09 * (ms * 0.0063 + k * 2.4).sin() + 0.05 * (ms * 0.0141 + k * 1.3).sin()) * t;
        // the near ones lower, so the figure shows
        let tall = if front { 0.7 * tall } else { tall };
        flame(p, x + 0.72 * t * a.cos(), y + 0.31 * t * a.sin(), 0.075 * t, tall, 0.05 * t * (ms * 0.005 + k * 1.7).sin(), 0.9);
    }
}

/// Emberheart's three wisps of fire circling them, tails streaming; far side and near as `shards`.
fn wisps(p: &mut Pen, x: f32, y: f32, t: f32, ms: f32, front: bool) {
    for i in 0..3 {
        let a = ms * 0.0016 + i as f32 * TAU / 3.0;
        if (a.sin() >= 0.0) != front {
            continue;
        }
        let at = |b: f32| [x + 0.64 * t * b.cos(), y - 0.6 * t + 0.21 * t * b.sin() + 0.05 * t * (b * 2.0 + i as f32).sin()];
        let tail: Vec<[f32; 2]> = (0..9).map(|k| at(a - k as f32 * 0.13)).collect();
        stroke(p, &tail, 0.085 * t, 0.015 * t, &FLAME[1..], 0.55, 0.05);
        let q = at(a);
        blob(p, q[0], q[1], 0.2 * t, 0.2 * t, 0xFF8A30, 0.45);
        orb(p, q[0], q[1], 0.05 * t, 0xFFD066, 1.0);
    }
}

/// Constellation's seven stars wheeling round them, light running along the lines between; far
/// side and near as `shards`.
fn figure(p: &mut Pen, x: f32, y: f32, t: f32, ms: f32, front: bool) {
    const LIFT: [f32; 7] = [0.0, 0.2, 0.05, 0.28, 0.1, 0.24, 0.02];
    let spin = ms * 0.00045;
    let at = |i: usize| {
        let a = spin + (i % 7) as f32 * TAU / 7.0;
        ([x + 0.78 * t * a.cos(), y - (0.55 + LIFT[i % 7]) * t + 0.25 * t * a.sin()], a.sin())
    };
    for i in 0..7 {
        let ((a, da), (b, db)) = (at(i), at(i + 1));
        if (da + db >= 0.0) != front {
            continue;
        }
        p.line(a, b, 0.05 * t, 0x5A3CC8, 0.3);
        p.line(a, b, 0.018 * t, 0xD8CCFF, 0.7);
        let k = (ms * 0.0006 + i as f32 / 7.0).fract();
        orb(p, a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, 0.018 * t, 0xE6D8FF, bell(k));
    }
    for i in 0..7 {
        let (q, d) = at(i);
        if (d >= 0.0) != front {
            continue;
        }
        let tw = 0.8 + 0.2 * (ms * 0.003 + i as f32 * 1.7).sin();
        blob(p, q[0], q[1], 0.17 * t, 0.17 * t, VIOLET, 0.5 * tw);
        star(p, q[0], q[1], (0.15 + 0.03 * d) * t * tw, if i % 3 == 0 { 0xFFE9A8 } else { 0xE6D8FF }, 0.8 + 0.2 * d);
    }
}

/// A shooting star over their head, early in each life of `cycle`, now from one side, now the other.
fn falling_star(p: &mut Pen, x: f32, y: f32, t: f32, (ph, c): (f32, u32)) {
    if ph >= 0.24 {
        return;
    }
    let k = ph / 0.24;
    let dir = if h(c, 7) < 0.5 { 1.0 } else { -1.0 };
    let (sx, sy) = (x - dir * (1.0 - 1.9 * k) * t, y - (1.75 - 0.5 * k) * t);
    let a = bell(k).sqrt();
    let back = 0.6 * t * a;
    stroke(p, &[[sx, sy], [sx - dir * back, sy - 0.27 * back]], 0.045 * t, 0.008 * t, &[0xFFFFFF, 0xD8C8FF, 0x8C6CF0], 0.8 * a, 0.0);
    star(p, sx, sy, 0.13 * t, 0xFFFFFF, a);
}

/// Pyreheart's heart, a beat every 1.4 s: two quick thumps, then rest (0 to 1). (Ours too, at low
/// health: `lowhp.rs`.)
pub fn heartbeat(ms: f32) -> f32 {
    let k = (ms / 1400.0).fract();
    let thump = |at: f32, strength: f32| strength * (1.0 - ((k - at) / 0.09).abs()).max(0.0);
    thump(0.1, 1.0) + thump(0.3, 0.65)
}

/// What lies on the ground under a wearer, and their marks behind them. `to_screen` puts a world
/// spot on the screen.
pub fn ground(r: &mut Renderer, w: &Wearer, trails: &Trails, to_screen: &dyn Fn(f64, f64) -> [f32; 2], now: i32) {
    let mut p = Pen { r, alpha: w.alpha };
    let (x, y, t) = (w.x, w.y, w.tile * w.size);
    let ms = now as f32;
    match w.aura {
        SNOWFALL => {
            // a snowflake of light lying under them, turning
            blob(&mut p, x, y, 0.72 * t, 0.31 * t, ICE, 0.3 + 0.05 * (ms * 0.002).sin());
            flake(&mut p, x, y, 0.56 * t, 0.43, ms * 0.00025, 0xE8F8FF, 0.5);
        }
        FROSTCROWN => {
            blob(&mut p, x, y, 0.95 * t, 0.41 * t, ICE_DEEP, 0.4);
            let spin = ms * 0.0004;
            p.band(x, y, 0.76 * t, 0.33 * t, 0.94, 1.0, 0.0, TAU, 0xBFE8FF, 0.7);
            p.band(x, y, 0.76 * t, 0.33 * t, 0.72, 0.75, 0.0, TAU, 0xBFE8FF, 0.45);
            // the runes between its rings, turning, each lighting in its turn
            for i in 0..12 {
                let a = spin + i as f32 * TAU / 12.0;
                let lit = (ms * 0.002 - i as f32 * TAU / 12.0).sin().max(0.0);
                p.band(x, y, 0.76 * t, 0.33 * t, 0.79, 0.9, a, a + if i % 3 == 0 { 0.2 } else { 0.09 }, 0xF4FCFF, 0.35 + 0.6 * lit);
            }
            flake(&mut p, x, y, 0.5 * t, 0.43, -spin * 1.5, 0xE8F8FF, 0.6);
            // cold going out from under them
            let (ph, _) = cycle(now, 0, 2600);
            p.band(x, y, (0.2 + 0.7 * ph) * t, (0.09 + 0.3 * ph) * t, 0.92, 1.0, 0.0, TAU, 0xE8F8FF, 0.45 * bell(ph));
            shards(&mut p, x, y, t, ms, false);
        }
        CINDERS => {
            let breathe = 0.85 + 0.15 * (ms * 0.0021).sin() * (ms * 0.0013).cos();
            blob(&mut p, x, y, 0.78 * t, 0.34 * t, 0xFF6A2A, 0.34 * breathe);
            blob(&mut p, x, y, 0.4 * t, 0.17 * t, 0xFFC25A, 0.35 * breathe);
            // coals round their feet, one and another flaring up
            for i in 0..7u32 {
                let a = i as f32 * TAU / 7.0 + 0.5 * h(i, 3);
                let d = (0.34 + 0.2 * h(i, 5)) * t;
                let (cx, cy) = (x + d * a.cos(), y + 0.43 * d * a.sin());
                let heat = 0.5 + 0.5 * (ms * 0.0023 + i as f32 * 2.1).sin();
                blob(&mut p, cx, cy, 0.07 * t, 0.04 * t, ramp(&[0xC03018, 0xFFC860], heat), 0.5 + 0.4 * heat);
                if heat > 0.55 {
                    flame(&mut p, cx, cy, 0.035 * t, 0.2 * t * (heat - 0.55) / 0.45, 0.02 * t * (ms * 0.012 + i as f32).sin(), 0.9);
                }
            }
        }
        EMBERHEART => {
            blob(&mut p, x, y, 1.1 * t, 0.48 * t, 0xFF5A20, 0.42);
            p.band(x, y, 0.74 * t, 0.32 * t, 0.9, 1.0, 0.0, TAU, 0xFFA040, 0.45);
            p.band(x, y, 0.5 * t, 0.215 * t, 0.95, 1.0, 0.0, TAU, 0xFF7A30, 0.35);
            fire_ring(&mut p, x, y, t, ms, false);
            wisps(&mut p, x, y, t, ms, false);
        }
        STARDUST => {
            blob(&mut p, x, y, 0.62 * t, 0.27 * t, 0xB89BFF, 0.3);
            // dust winding in round their feet
            for i in 0..22u32 {
                let k = i as f32 / 21.0;
                let a = -ms * 0.0005 + (i % 2) as f32 * PI + k * 3.6;
                let d = (0.16 + 0.5 * k) * t;
                let tw = 0.6 + 0.4 * (ms * 0.003 + i as f32 * 2.7).sin();
                blob(&mut p, x + d * a.cos(), y + 0.43 * d * a.sin(), 0.035 * t, 0.03 * t, STARS[(i % 3) as usize], 0.8 * tw * (1.0 - 0.5 * k));
            }
        }
        CONSTELLATION => {
            night(&mut p, x, y, 1.0 * t, 0x20125C, 0.75);
            blob(&mut p, x, y, 0.55 * t, 0.24 * t, 0x9A5CF0, 0.4);
            // a chart of the sky: its rings, and the hours marked on them
            p.band(x, y, 0.8 * t, 0.345 * t, 0.96, 1.0, 0.0, TAU, 0xD8C8FF, 0.6);
            p.band(x, y, 0.54 * t, 0.23 * t, 0.95, 1.0, 0.0, TAU, VIOLET, 0.45);
            for i in 0..12u32 {
                let a = i as f32 * TAU / 12.0 - ms * 0.0002;
                let tw = 0.5 + 0.5 * (ms * 0.003 + i as f32 * 2.1).sin();
                let (sx, sy) = (x + 0.785 * t * a.cos(), y + 0.338 * t * a.sin());
                if i % 3 == 0 {
                    star(&mut p, sx, sy, 0.1 * t * (0.6 + 0.4 * tw), 0xE6D8FF, 0.7 + 0.3 * tw);
                } else {
                    blob(&mut p, sx, sy, 0.035 * t, 0.03 * t, 0xFFFFFF, 0.4 + 0.5 * tw);
                }
            }
            figure(&mut p, x, y, t, ms, false);
        }
        _ => {}
    }
    let Some(skin) = w.skin else { return };
    let tile = w.tile;
    match skin {
        SkinLook::Archmage => {
            // a rune of frost under him, turning, and crystals growing in his footsteps
            blob(&mut p, x, y, 0.66 * t, 0.28 * t, ICE_DEEP, 0.34);
            flake(&mut p, x, y, 0.52 * t, 0.43, ms * 0.0003, 0xDFF4FF, 0.5);
            p.band(x, y, 0.58 * t, 0.25 * t, 0.95, 1.0, 0.0, TAU, 0xBFE8FF, 0.4);
            for (mx, my, age, left) in trails.marks(w.id, now) {
                let [sx, sy] = to_screen(mx, my);
                let sx = sx + if left { -0.07 } else { 0.07 } * tile;
                // up quickly, then melting
                let k = (age * 8.0).min(1.0) * (1.0 - age);
                blob(&mut p, sx, sy, 0.17 * tile, 0.08 * tile, ICE, 0.5 * k);
                for (dx, tall, lean) in [(-0.05, 0.16, -0.35), (0.05, 0.15, 0.4), (0.0, 0.26, 0.05)] {
                    crystal(&mut p, sx + dx * tile, sy - 0.42 * tall * k * tile, 0.07 * tile * k, tall * k * tile, lean, (1.6 * k).min(1.0));
                }
            }
        }
        SkinLook::Winterguard => {
            // frost mist rolling round his feet
            blob(&mut p, x, y, 0.6 * t, 0.26 * t, ICE, 0.22);
            for i in 0..8u32 {
                let (ph, c) = cycle(now, i, 3200);
                let a = h(i, c) * TAU + ph * 0.9;
                let d = (0.2 + 0.38 * h(i + 9, c) + 0.1 * ph) * t;
                blob(&mut p, x + d * a.cos(), y + 0.43 * d * a.sin(), (0.2 + 0.2 * ph) * t, (0.09 + 0.08 * ph) * t, 0xE8F4FF, 0.3 * bell(ph));
            }
            for (mx, my, age, left) in trails.marks(w.id, now) {
                let [sx, sy] = to_screen(mx, my);
                let sx = sx + if left { -0.09 } else { 0.09 } * tile;
                let k = 1.0 - age;
                blob(&mut p, sx, sy, 0.16 * tile, 0.085 * tile, ICE_DEEP, 0.5 * k);
                p.band(sx, sy, 0.06 * tile, 0.036 * tile, 0.0, 1.0, 0.0, TAU, 0xE8F8FF, 0.65 * k);
                flake(&mut p, sx, sy, 0.13 * tile * (0.4 + 0.6 * (age * 5.0).min(1.0)), 0.5, mx as f32, 0xFFFFFF, 0.6 * k);
            }
        }
        SkinLook::Aurora => {
            // the lights streaming behind her, a curtain hung along the way she came
            blob(&mut p, x, y, 0.58 * t, 0.25 * t, 0x4EE0A8, 0.3);
            let marks = trails.marks(w.id, now);
            let mut hung: Vec<([f32; 2], f32, u32, f32)> = marks.iter().map(|&(mx, my, age, _)| {
                let tall = (0.62 + 0.16 * (ms * 0.004 + age * 9.0).sin()) * tile * (1.0 - 0.5 * age);
                (to_screen(mx, my), tall, ramp(&AURORA, (age * 0.9 + ms * 0.0002).fract()), 0.55 * (1.0 - age))
            }).collect();
            if !hung.is_empty() {
                hung.push(([x, y], 0.7 * tile, ramp(&AURORA, (ms * 0.0002).fract()), 0.5));
                hung.retain(|m| (m.0[0] - x).hypot(m.0[1] - y) < 6.0 * tile);
                veil(&mut p, &hung);
            }
        }
        SkinLook::Ronin => {
            // a line of fire where he ran, dying down
            p.glow(x, y, 0.5 * t, 0.21 * t, 0xFF7A28, 0.2 + 0.04 * (ms * 0.005).sin());
            let marks: Vec<_> = trails.marks(w.id, now).into_iter().map(|(mx, my, age, _)| (to_screen(mx, my), age)).collect();
            for m in marks.windows(2) {
                let k = 1.0 - m[1].1;
                p.line(m[0].0, m[1].0, 0.07 * tile * k, 0xFF6020, 0.55 * k);
                p.line(m[0].0, m[1].0, 0.03 * tile * k, 0xFFF2A0, 0.8 * k);
            }
            for (i, (at, age)) in marks.iter().enumerate() {
                let k = 1.0 - age;
                let lick = (0.1 + 0.07 * (ms * 0.012 + i as f32 * 2.3).sin().abs()) * tile * k;
                flame(&mut p, at[0], at[1], 0.06 * tile * k, 1.9 * lick, 0.03 * tile * (ms * 0.01 + i as f32).sin(), 0.9 * k);
            }
        }
        SkinLook::Slagborn => {
            // the ground splitting under him, the cracks breathing
            let heat = 0.5 + 0.5 * (ms * 0.0022).sin();
            p.glow(x, y, 0.62 * t, 0.27 * t, 0xFF5A18, 0.2 + 0.1 * heat);
            for i in 0..7u32 {
                let a = i as f32 * TAU / 7.0 + 0.3 * h(i, 1);
                let at = |d: f32, bend: f32| [x + d * t * (a + bend).cos(), y + 0.42 * d * t * (a + bend).sin()];
                let bend = 0.5 * (h(i, 2) - 0.5);
                let (p0, p1, p2) = (at(0.1, 0.0), at(0.32, bend), at(0.5 + 0.14 * h(i, 3), -bend));
                for (wide, c, al) in [(0.05, 0xB02010, 0.6), (0.022, 0xFFB040, 0.55 + 0.4 * heat)] {
                    p.line(p0, p1, wide * t, c, al);
                    p.line(p1, p2, wide * 0.6 * t, c, al * 0.8);
                }
            }
            // his steps, glowing and cooling to black
            for (mx, my, age, left) in trails.marks(w.id, now) {
                let [sx, sy] = to_screen(mx, my);
                let sx = sx + if left { -0.09 } else { 0.09 } * tile;
                p.band(sx, sy, 0.08 * tile, 0.045 * tile, 0.0, 1.0, 0.0, TAU, ramp(&FIRE, (age * 1.6).min(1.0)), 0.8 * (1.0 - age));
                p.glow(sx, sy, 0.15 * tile, 0.08 * tile, 0xFF6020, 0.4 * (1.0 - age));
            }
        }
        SkinLook::Pyreheart => {
            let beat = heartbeat(ms);
            p.glow(x, y, (0.46 + 0.14 * beat) * t, (0.19 + 0.06 * beat) * t, 0xFF6A2A, 0.16 + 0.2 * beat);
            for (i, (mx, my, age, _)) in trails.marks(w.id, now).into_iter().enumerate() {
                let [sx, sy] = to_screen(mx, my);
                let k = 1.0 - age;
                mote(&mut p, sx + (h(i as u32, 3) - 0.5) * 0.2 * tile, sy - age * 0.3 * tile, 0.05 * tile * k, ramp(&FIRE, age), k);
                p.glow(sx, sy, 0.14 * tile, 0.06 * tile, 0xFF6020, 0.25 * k);
            }
        }
        SkinLook::Phoenix => {
            // a ring of flame round their feet, and ash where they stepped
            p.glow(x, y, 0.72 * t, 0.31 * t, 0xFF8A2A, 0.26);
            fire_ring(&mut p, x, y, 0.8 * t, ms, false);
            // wings of fire from their back, beating slowly
            wings(&mut p, x, y, t, 0.55 * ms);
            for (mx, my, age, _) in trails.marks(w.id, now) {
                let [sx, sy] = to_screen(mx, my);
                p.glow(sx, sy, 0.2 * tile, 0.09 * tile, ramp(&FIRE, age), 0.5 * (1.0 - age));
                glint(&mut p, sx, sy - 0.25 * age * tile, 0.05 * tile * (1.0 - age), 0xFFE08A, 0.8 * (1.0 - age));
            }
        }
        SkinLook::Stargazer => {
            // an astrolabe laid on the ground: rings, hour marks, and a hand sweeping round
            let spin = ms * 0.0003;
            night(&mut p, x, y, 0.74 * t, 0x1E1660, 0.8);
            p.band(x, y, 0.62 * t, 0.265 * t, 0.93, 1.0, 0.0, TAU, 0xFFD24A, 0.9);
            p.band(x, y, 0.42 * t, 0.18 * t, 0.91, 1.0, 0.0, TAU, 0xFFE9A8, 0.75);
            for i in 0..12 {
                let a = spin + i as f32 * TAU / 12.0;
                let at = |d: f32| [x + d * t * a.cos(), y + 0.43 * d * t * a.sin()];
                p.line(at(if i % 3 == 0 { 0.47 } else { 0.54 }), at(0.6), 0.028 * t, 0xFFE9A8, 0.9);
            }
            let a = -ms * 0.0011;
            p.line([x, y], [x + 0.4 * t * a.cos(), y + 0.17 * t * a.sin()], 0.03 * t, 0xFFFFFF, 0.85);
            for (mx, my, age, _) in trails.marks(w.id, now) {
                let [sx, sy] = to_screen(mx, my);
                p.star(sx, sy, 0.13 * tile * (1.0 - 0.6 * age), 0.5, ms * 0.001, 0xFFD24A, 0.9 * (1.0 - age));
            }
        }
        SkinLook::Voidstep => {
            // the dark drawn in under them
            night(&mut p, x, y, 0.66 * t, 0x220A48, 0.85);
            for i in 0..2u32 {
                let (ph, _) = cycle(now, i * 2, 2200);
                let k = 1.0 - ph;
                p.band(x, y, (0.12 + 0.5 * k) * t, (0.05 + 0.21 * k) * t, 0.88, 1.0, 0.0, TAU, 0xFF6AD2, 0.85 * (ph * PI).sin());
            }
            // and themself, left behind as stardust
            for (i, (mx, my, age, _)) in trails.marks(w.id, now).into_iter().enumerate() {
                let [sx, sy] = to_screen(mx, my);
                let k = 1.0 - age;
                for j in 0..5u32 {
                    let (dx, up) = (h(i as u32, j) - 0.5, h(j, i as u32 + 7));
                    let c = if j % 2 == 0 { 0xB98CFF } else { 0xFF8AE0 };
                    mote(&mut p, sx + dx * (0.35 + 0.3 * age) * tile, sy - up * 0.8 * tile - age * 0.15 * tile, 0.075 * tile * k, c, 0.95 * k);
                }
                p.glow(sx, sy - 0.35 * tile, 0.24 * tile, 0.46 * tile, 0x4A1E9C, 0.5 * k);
            }
        }
        SkinLook::Moonlit => {
            // moonlight pooled on the ground, rippling, silver where she stepped
            let breath = 0.5 + 0.5 * (ms * 0.0014).sin();
            night(&mut p, x, y, 0.8 * t, 0x20347C, 0.7);
            p.glow(x, y, 0.6 * t, 0.26 * t, 0xC8D8FF, 0.5 + 0.1 * breath);
            p.glow(x, y, 0.3 * t, 0.13 * t, 0xFFFFFF, 0.45);
            let (ph, _) = cycle(now, 0, 3400);
            p.band(x, y, (0.3 + 0.45 * ph) * t, (0.13 + 0.19 * ph) * t, 0.94, 1.0, 0.0, TAU, 0xFFFFFF, 0.8 * (1.0 - ph));
            for (mx, my, age, left) in trails.marks(w.id, now) {
                let [sx, sy] = to_screen(mx, my);
                let sx = sx + if left { -0.07 } else { 0.07 } * tile;
                p.glow(sx, sy, 0.19 * tile, 0.09 * tile, 0x3C5CC0, 0.7 * (1.0 - age));
                p.glow(sx, sy, 0.1 * tile, 0.05 * tile, 0xF0F6FF, 0.95 * (1.0 - age));
                glint(&mut p, sx, sy - 0.3 * age * tile, 0.045 * tile * (1.0 - age), 0xFFFFFF, 0.6 * (1.0 - age));
            }
        }
        SkinLook::Constellation => {
            // a galaxy turning under it: two arms of stars wound about a bright heart
            night(&mut p, x, y, 0.92 * t, 0x1C1058, 0.85);
            p.glow(x, y, 0.5 * t, 0.21 * t, 0x9A4CE0, 0.5);
            p.glow(x, y, 0.28 * t, 0.12 * t, 0xFFC8F4, 0.7);
            let spin = ms * 0.0005;
            for arm in 0..2 {
                for i in 0..18u32 {
                    let k = i as f32 / 17.0;
                    let a = spin + arm as f32 * PI + k * 4.2;
                    let d = (0.12 + 0.62 * k) * t;
                    let tw = 0.55 + 0.45 * (ms * 0.004 + i as f32 * 2.7).sin();
                    let c = ramp(&[0xFFFFFF, 0xFFA0E2, 0xB89BFF, 0x7FA0FF], k);
                    mote(&mut p, x + d * a.cos(), y + 0.43 * d * a.sin(), (0.065 - 0.022 * k) * t, c, (1.0 - 0.3 * k) * tw);
                }
            }
            // its way behind it, star joined to star
            let marks: Vec<_> = trails.marks(w.id, now).into_iter().map(|(mx, my, age, _)| (to_screen(mx, my), age)).collect();
            for m in marks.windows(2) {
                p.line(m[0].0, m[1].0, 0.035 * tile, 0x7C8CFF, 0.85 * (1.0 - m[0].1));
            }
            for (at, age) in &marks {
                p.glow(at[0], at[1], 0.16 * tile, 0.1 * tile, 0x3C28A0, 0.7 * (1.0 - age));
                glint(&mut p, at[0], at[1], 0.11 * tile * (1.0 - age), 0xFFFFFF, 1.0 - age);
            }
        }
        SkinLook::Oracle => {
            // a ripple spreading under their feet
            let (ph, _) = cycle(now, 0, 2600);
            p.glow(x, y, 0.42 * t, 0.17 * t, 0x46E2D4, 0.1);
            p.band(x, y, (0.18 + 0.42 * ph) * t, (0.08 + 0.17 * ph) * t, 0.86, 1.0, 0.0, TAU, 0xBFF8F0, 0.3 * (1.0 - ph));
        }
        SkinLook::Moonbloom => {
            p.glow(x, y, 0.58 * t, 0.24 * t, 0xD8D0FF, 0.14 + 0.04 * (ms * 0.0015).sin());
        }
        SkinLook::Archdruid => {
            p.glow(x, y, 0.5 * t, 0.2 * t, 0x8CE07A, 0.1);
            // grass springing up where it stepped, and wilting
            for (mx, my, age, left) in trails.marks(w.id, now) {
                let [sx, sy] = to_screen(mx, my);
                let sx = sx + if left { -0.07 } else { 0.07 } * tile;
                let grow = (age * 4.0).min(1.0) * (1.0 - age);
                for (dx, lean, c) in [(-0.04, -0.03, 0x5AAE48), (0.0, 0.01, 0x8CE07A), (0.04, 0.03, 0x5AAE48)] {
                    let base = [sx + dx * tile, sy];
                    p.line(base, [base[0] + lean * tile, sy - 0.11 * tile * grow], 0.025 * tile, c, 0.8 * grow);
                }
            }
        }
        SkinLook::Lotus => {
            // a lotus of light turning slowly under them
            let spin = ms * 0.0004;
            p.glow(x, y, 0.55 * t, 0.23 * t, 0xFF9AC8, 0.14);
            for i in 0..8 {
                let a = spin + i as f32 * TAU / 8.0;
                let at = |r: f32, b: f32| [x + r * t * b.cos(), y + 0.42 * r * t * b.sin()];
                let (c, al) = if i % 2 == 0 { (0xFF9AC8, 0.32) } else { (0xFFD0E4, 0.24) };
                p.tri([at(0.08, a), at(0.26, a - 0.34), at(0.5, a)], c, al);
                p.tri([at(0.08, a), at(0.26, a + 0.34), at(0.5, a)], c, al);
            }
            p.glow(x, y, 0.12 * t, 0.05 * t, 0xFFE070, 0.5);
        }
        SkinLook::Ember => {
            p.glow(x, y, 0.5 * t, 0.21 * t, 0xFF6020, 0.12 + 0.05 * (ms * 0.011).sin().abs());
        }
        SkinLook::Storm => {
            let flick = h(7, (now / 70) as u32);
            p.glow(x, y, 0.48 * t, 0.2 * t, 0x60C8FF, 0.08 + 0.08 * flick);
        }
        SkinLook::Jade => {
            // mist curling round their feet
            for i in 0..5u32 {
                let (ph, c) = cycle(now, i, 3000);
                let a = h(i, c) * TAU + ph * 1.2;
                let d = (0.18 + 0.3 * h(i + 5, c)) * t;
                p.glow(x + d * a.cos(), y + 0.45 * d * a.sin(), (0.2 + 0.18 * ph) * t, (0.09 + 0.06 * ph) * t, 0xC8F0DC, 0.2 * (ph * PI).sin());
            }
        }
        SkinLook::Grandmaster => {
            p.glow(x, y, 0.55 * t, 0.22 * t, 0xFFD86A, 0.12 + 0.04 * (ms * 0.002).sin());
            // golden lotuses blooming where it stepped, and fading
            for (mx, my, age, _) in trails.marks(w.id, now) {
                let [sx, sy] = to_screen(mx, my);
                let open = (age * 5.0).min(1.0);
                let fade = 1.0 - age;
                for i in 0..6 {
                    let a = i as f32 * TAU / 6.0 + 0.3;
                    let r = 0.09 * tile * open;
                    let tip = [sx + r * a.cos(), sy + 0.45 * r * a.sin()];
                    let l = [sx + 0.45 * r * (a - 0.5).cos(), sy + 0.2 * r * (a - 0.5).sin()];
                    let rr = [sx + 0.45 * r * (a + 0.5).cos(), sy + 0.2 * r * (a + 0.5).sin()];
                    p.tri([[sx, sy], l, tip], 0xFFD86A, 0.75 * fade);
                    p.tri([[sx, sy], rr, tip], 0xFFF0B0, 0.75 * fade);
                }
                p.dot(sx, sy, 0.025 * tile, 0xFFFFFF, fade);
            }
        }
        SkinLook::Avatar => {
            // a wheel of light turning under its feet: a rim, eight spokes, a golden heart
            let spin = ms * 0.0005;
            p.glow(x, y, 0.6 * t, 0.25 * t, 0xFFC850, 0.13 + 0.04 * (ms * 0.002).sin());
            p.band(x, y, 0.5 * t, 0.21 * t, 0.86, 1.0, 0.0, TAU, 0xFFD86A, 0.35);
            for i in 0..8 {
                let a = spin + i as f32 * TAU / 8.0;
                let at = |r: f32| [x + r * t * a.cos(), y + 0.42 * r * t * a.sin()];
                p.line(at(0.1), at(0.46), 0.025 * t, 0xFFE9A0, 0.35);
                p.dot(at(0.46)[0], at(0.46)[1], 0.035 * t, 0xFFF4D0, 0.6);
            }
            p.glow(x, y, 0.12 * t, 0.05 * t, 0xFFFFFF, 0.45);
        }
        SkinLook::Pharaoh => {
            p.glow(x, y, 0.48 * t, 0.2 * t, 0xF0B850, 0.12 + 0.03 * (ms * 0.0015).sin());
        }
        SkinLook::Frost => {
            p.glow(x, y, 0.46 * t, 0.19 * t, 0x9AD8FF, 0.1);
            p.band(x, y, 0.4 * t, 0.17 * t, 0.88, 1.0, 0.0, TAU, 0xE0F6FF, 0.2 + 0.06 * (ms * 0.002).sin());
        }
        SkinLook::Usurper => {
            p.glow(x, y, 0.46 * t, 0.19 * t, 0x901020, 0.12 + 0.04 * (ms * 0.003).sin());
        }
        SkinLook::Hollow => {
            // a cold mist low round the empty armour
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 3200);
                let a = h(i, c) * TAU + ph;
                let d = (0.15 + 0.25 * h(i + 4, c)) * t;
                p.glow(x + d * a.cos(), y + 0.45 * d * a.sin(), (0.18 + 0.12 * ph) * t, (0.08 + 0.05 * ph) * t, 0x7AA8D8, 0.12 * (ph * PI).sin());
            }
        }
        SkinLook::Eclipse => {
            // a thin ring of pale light on the ground, as the corona over its head
            p.glow(x, y, 0.5 * t, 0.21 * t, 0x4050A0, 0.1);
            p.band(x, y, 0.46 * t, 0.19 * t, 0.9, 1.0, 0.0, TAU, 0xFFF0C8, 0.18 + 0.06 * (ms * 0.0015).sin());
        }
        SkinLook::Hammerhead => {
            // its sense reaching out: rings pulsing out over the ground, one after another
            for i in 0..2u32 {
                let (ph, _) = cycle(now, i * 7919 / 2, 1800);
                let k = 0.25 + 0.6 * ph;
                p.band(x, y, k * t, 0.42 * k * t, 0.9, 1.0, 0.0, TAU, 0x9AE8FF, 0.3 * (1.0 - ph));
            }
        }
        SkinLook::Tiger => {
            p.glow(x, y, 0.46 * t, 0.19 * t, 0xC06020, 0.1 + 0.03 * (ms * 0.002).sin());
        }
        SkinLook::Lantern => {
            // the deep's own light pooling under it, breathing slowly
            p.glow(x, y, 0.5 * t, 0.21 * t, 0x30A8E0, 0.12 + 0.06 * (ms * 0.0016).sin());
        }
        SkinLook::Whale => {
            // calm water: a ring of foam drifting out
            p.glow(x, y, 0.5 * t, 0.21 * t, 0x3C90C8, 0.1);
            let ph = (ms / 2400.0).fract();
            p.band(x, y, (0.3 + 0.25 * ph) * t, (0.13 + 0.1 * ph) * t, 0.85, 1.0, 0.0, TAU, 0xE8F6FF, 0.22 * (1.0 - ph));
        }
        SkinLook::Plague => {
            p.glow(x, y, 0.46 * t, 0.19 * t, 0x40C050, 0.12 + 0.03 * (ms * 0.0017).sin());
        }
        SkinLook::Bride => {
            p.glow(x, y, 0.48 * t, 0.2 * t, 0xB0BCF8, 0.13 + 0.03 * (ms * 0.0013).sin());
        }
        SkinLook::Gravedigger => {
            // the lantern's light on the ground, never quite still
            let f = 0.16 + 0.025 * (ms * 0.007).sin() + 0.02 * (ms * 0.0173).sin();
            p.glow(x, y, 0.62 * t, 0.26 * t, 0xFFC050, f);
        }
        SkinLook::Moonmoth => {
            p.glow(x, y, 0.48 * t, 0.2 * t, 0xA0F0C0, 0.1 + 0.04 * (ms * 0.0015).sin());
        }
        SkinLook::Soulreaver => {
            // the ground split in a ring round it, green fire breathing in the cracks
            let breath = 0.5 + 0.5 * (ms * 0.0022).sin();
            p.glow(x, y, 0.72 * t, 0.3 * t, 0x20B080, 0.16 + 0.06 * breath);
            for i in 0..7u32 {
                let a = i as f32 * TAU / 7.0 + 0.4;
                let (r0, r1) = (0.3 + 0.06 * h(i, 3), 0.52 + 0.1 * h(i, 5));
                let bend = a + 0.22 * (h(i, 7) - 0.5) * 2.0;
                let at = |r: f32, a: f32| [x + r * t * a.cos(), y + 0.42 * r * t * a.sin()];
                let mid = at((r0 + r1) / 2.0, bend);
                p.line(at(r0, a), mid, 0.028 * t, 0x78FFC8, 0.3 + 0.25 * breath);
                p.line(mid, at(r1, a), 0.016 * t, 0x30D098, 0.25 + 0.25 * breath);
            }
        }
        SkinLook::Megalodon => {
            // dark water churning under it, and a great fin's shadow circling through it
            p.glow(x, y, 0.75 * t, 0.32 * t, 0x08182C, 0.35);
            p.band(x, y, 0.7 * t, 0.3 * t, 0.82, 1.0, ms * 0.0012, ms * 0.0012 + PI, 0x3C6890, 0.18);
            let a = -ms * 0.0011;
            let (fx, fy) = (x + 0.6 * t * a.cos(), y + 0.26 * t * a.sin());
            let dir = if a.sin() >= 0.0 { 1.0 } else { -1.0 };
            let (h, w) = (0.24 * t, 0.16 * t);
            p.tri([[fx + dir * w * 0.5, fy], [fx - dir * w, fy], [fx - dir * w * 0.55, fy - h]], 0x182838, 0.55);
            p.glow(fx - dir * w * 1.3, fy, 0.14 * t, 0.05 * t, 0xE8F6FF, 0.2);
        }
        SkinLook::Herald => {
            p.glow(x, y, 0.48 * t, 0.2 * t, 0xFFB078, 0.12 + 0.04 * (ms * 0.0014).sin());
        }
        SkinLook::Raven => {
            p.glow(x, y, 0.5 * t, 0.21 * t, 0x180810, 0.3);
        }
        SkinLook::Valkyrie => {
            p.glow(x, y, 0.46 * t, 0.19 * t, 0x4C7CD8, 0.1);
            p.band(x, y, 0.42 * t, 0.18 * t, 0.88, 1.0, 0.0, TAU, 0xB8F0FF, 0.16 + 0.06 * (ms * 0.0025).sin());
        }
        SkinLook::Seraph => {
            // a violet glow, and an arc of it turning slowly round
            p.glow(x, y, 0.5 * t, 0.21 * t, 0x6030A8, 0.16 + 0.05 * (ms * 0.0013).sin());
            p.band(x, y, 0.46 * t, 0.19 * t, 0.86, 1.0, ms * 0.0009, ms * 0.0009 + 2.2, 0xC890FF, 0.22);
        }
        SkinLook::Sovereign => {
            // a ring of gold light, as the Descent leaves where she lands
            p.glow(x, y, 0.62 * t, 0.26 * t, 0xFFC850, 0.12 + 0.03 * (ms * 0.0016).sin());
            p.band(x, y, 0.56 * t, 0.24 * t, 0.9, 1.0, 0.0, TAU, 0xFFF0B8, 0.24);
        }
        SkinLook::Ashen => {
            // a faint ember glow, as of a fire banked under ash
            p.glow(x, y, 0.46 * t, 0.19 * t, 0xD05A20, 0.1 + 0.04 * (ms * 0.0021).sin());
        }
        SkinLook::Pactbinder => {
            // a summoning circle: two rings of violet light, runes on the outer one turning
            // slowly one way, the inner ring's spokes the other
            let breath = 0.5 + 0.5 * (ms * 0.0014).sin();
            let (rx, ry) = (0.62 * t, 0.26 * t);
            p.glow(x, y, rx, ry, 0x3A1870, 0.18 + 0.05 * breath);
            p.band(x, y, rx, ry, 0.92, 1.0, 0.0, TAU, 0xB070FF, 0.22 + 0.08 * breath);
            p.band(x, y, rx, ry, 0.6, 0.66, 0.0, TAU, 0x9050E0, 0.18);
            let turn = ms * 0.00035;
            for i in 0..6u32 {
                let a = turn + i as f32 * TAU / 6.0;
                let (cx, cy) = (x + 0.8 * rx * a.cos(), y + 0.8 * ry * a.sin());
                let (s, rune) = (0.045 * t, 0xE0C0FF);
                let al = 0.35 + 0.25 * (ms * 0.003 + i as f32 * 1.3).sin().max(0.0);
                // each rune a little mark of its own: a bar and a tick, turned by its place
                let k = (i % 3) as f32 * 0.9 + a;
                p.line([cx - s * k.cos(), cy - 0.5 * s * k.sin()], [cx + s * k.cos(), cy + 0.5 * s * k.sin()], 0.018 * t, rune, al);
                p.dot(cx + 0.6 * s * (k + 1.6).cos(), cy + 0.3 * s * (k + 1.6).sin(), 0.022 * t, rune, al);
            }
            for i in 0..3u32 {
                let a = -turn * 1.6 + i as f32 * TAU / 3.0;
                let at = |k: f32| [x + k * rx * a.cos(), y + k * ry * a.sin()];
                p.line(at(0.12), at(0.6), 0.016 * t, 0xA060F0, 0.2);
            }
        }
        SkinLook::Minstrel => {
            p.glow(x, y, 0.46 * t, 0.19 * t, 0xE86A8A, 0.1 + 0.03 * (ms * 0.0017).sin());
        }
        SkinLook::Skald => {
            // a hearth's light, flickering
            let flick = 0.8 + 0.2 * (ms * 0.013).sin() * (ms * 0.007).cos();
            p.glow(x, y, 0.48 * t, 0.2 * t, 0xE08A3C, 0.12 * flick);
        }
        SkinLook::Phantom => {
            // a pale mist low round it, drifting
            for i in 0..3u32 {
                let (ph, c) = cycle(now, i, 3400);
                let a = h(i, c) * TAU + ph;
                let d = (0.12 + 0.2 * h(i + 4, c)) * t;
                p.glow(x + d * a.cos(), y + 0.45 * d * a.sin(), (0.16 + 0.1 * ph) * t, (0.07 + 0.04 * ph) * t, 0xB8B0D8, 0.12 * (ph * PI).sin());
            }
        }
        SkinLook::Maestro => {
            // the staff in gold on the ground, its five lines, one note riding them round
            let (rx, ry) = (0.6 * t, 0.26 * t);
            p.glow(x, y, rx, ry, 0x1C2450, 0.16);
            for k in 0..5 {
                let at = 0.78 + 0.055 * k as f32;
                p.band(x, y, rx, ry, at, at + 0.022, 0.0, TAU, 0xF0C860, if k == 2 { 0.3 } else { 0.18 });
            }
            let a = ms * 0.0008;
            let k = 0.79 + 0.055 * (2.0 + 2.0 * (ms * 0.0021).sin()).round();
            let (nx, ny) = (x + k * rx * a.cos(), y + k * ry * a.sin());
            p.dot(nx, ny, 0.04 * t, 0xFFE8A0, 0.75);
            p.line([nx + 0.035 * t, ny], [nx + 0.035 * t, ny - 0.14 * t], 0.016 * t, 0xFFE8A0, 0.75);
        }
        SkinLook::Oni => {
            p.glow(x, y, 0.48 * t, 0.2 * t, 0xD02028, 0.13 + 0.05 * (ms * 0.0021).sin());
        }
        SkinLook::Kitsune => {
            p.glow(x, y, 0.46 * t, 0.19 * t, 0xA8E0FF, 0.13 + 0.03 * (ms * 0.0016).sin());
        }
        SkinLook::Viper => {
            p.glow(x, y, 0.44 * t, 0.18 * t, 0x70D040, 0.11);
            // where the last drop fell, spreading
            let (ph, c) = cycle(now, 0, 2400);
            if ph > 0.5 {
                let k = (ph - 0.5) * 2.0;
                let dx = x + (h(0, c) - 0.5) * 0.7 * t;
                p.band(dx, y, (0.04 + 0.14 * k) * t, (0.02 + 0.06 * k) * t, 0.75, 1.0, 0.0, TAU, 0x98F040, 0.5 * (1.0 - k));
            }
        }
        SkinLook::Asura => {
            let breath = 0.5 + 0.5 * (ms * 0.0016).sin();
            p.glow(x, y, 0.58 * t, 0.25 * t, 0xC01C30, 0.13 + 0.04 * breath);
            p.band(x, y, 0.56 * t, 0.24 * t, 0.95, 1.0, 0.0, TAU, 0xFF5060, 0.3 + 0.1 * breath);
            // three blades standing in the air behind him, fanned, each stirring in its turn
            for i in 0..3 {
                let lean = (i as f32 - 1.0) * 0.5;
                let stir = 0.04 * t * (ms * 0.0019 + i as f32 * 1.7).sin();
                let (ux, uy) = (lean.sin(), -lean.cos());
                let from = [x + 0.5 * t * ux, y - 0.5 * t + 0.45 * t * uy + stir];
                let guard = [from[0] + 0.1 * t * ux, from[1] + 0.1 * t * uy];
                let tip = [from[0] + 0.62 * t * ux, from[1] + 0.62 * t * uy];
                p.line(from, guard, 0.035 * t, 0x8A2030, 0.6);
                p.line(guard, tip, 0.05 * t, 0xFF6070, 0.22);
                p.line(guard, tip, 0.026 * t, 0xE8EEFF, 0.6);
                p.line([guard[0] - 0.05 * t * uy, guard[1] + 0.05 * t * ux], [guard[0] + 0.05 * t * uy, guard[1] - 0.05 * t * ux], 0.025 * t, 0xFFD060, 0.65);
            }
        }
        SkinLook::WhiteStar => {
            // stars left where he stepped, shrinking as they fade
            for (mx, my, age, left) in trails.marks(w.id, now) {
                let [sx, sy] = to_screen(mx, my);
                let side = if left { -0.1 } else { 0.1 };
                let (cx, cy, fade) = (sx + side * tile, sy + 0.3 * side * tile, 1.0 - age);
                p.glow(cx, cy, 0.16 * tile, 0.08 * tile, 0xFFD870, 0.4 * fade);
                p.star(cx, cy, 0.11 * tile * (0.4 + 0.6 * fade), 0.55, 0.4, 0xFFF0B0, fade);
            }
            // pale marble light, a double ring of gold, and the white star turning slowly in it
            let breath = 0.5 + 0.5 * (ms * 0.0018).sin();
            p.glow(x, y, 0.7 * t, 0.3 * t, 0xF4F6FF, 0.2 + 0.06 * breath);
            p.band(x, y, 0.58 * t, 0.25 * t, 0.94, 1.0, 0.0, TAU, 0xFFD060, 0.6);
            p.band(x, y, 0.58 * t, 0.25 * t, 0.84, 0.87, 0.0, TAU, 0xFFE9A0, 0.35);
            p.star(x, y, 0.5 * t, 0.43, ms * 0.0005, 0xFFC040, 0.85);
            p.star(x, y, 0.42 * t, 0.43, ms * 0.0005, 0xFFFFFF, 0.7 + 0.25 * breath);
        }
        SkinLook::Warden | SkinLook::Hermit | SkinLook::Harlequin | SkinLook::Breeze => {}
    }
}

/// What floats in the air round a wearer.
pub fn air(r: &mut Renderer, w: &Wearer, now: i32) {
    let mut p = Pen { r, alpha: w.alpha };
    let (x, y, t) = (w.x, w.y, w.tile * w.size);
    let ms = now as f32;
    match w.aura {
        SNOWFALL => {
            for i in 0..12u32 {
                let (ph, c) = cycle(now, i, 4200);
                let sway = 0.1 * t * (ph * 5.0 + i as f32 * 1.7).sin();
                let (fx, fy) = (x + (h(i, c) - 0.5) * 1.5 * t + sway, y - (1.6 - 1.55 * ph) * t);
                let a = bell(ph).sqrt();
                if i % 3 == 0 {
                    // a flake near enough to see its arms
                    let r = (0.075 + 0.04 * h(i + 5, c)) * t;
                    blob(&mut p, fx, fy, 1.5 * r, 1.5 * r, ICE, 0.35 * a);
                    flake(&mut p, fx, fy, r, 1.0, ph * 3.0 + i as f32, 0xFFFFFF, a);
                } else {
                    orb(&mut p, fx, fy, (0.018 + 0.014 * h(i + 5, c)) * t, ICE, 0.9 * a);
                }
            }
        }
        FROSTCROWN => {
            shards(&mut p, x, y, t, ms, true);
            // frost rising off the circle
            for i in 0..9u32 {
                let (ph, c) = cycle(now, i, 2600);
                let a = h(i, c) * TAU + ph * 0.8;
                orb(&mut p, x + 0.7 * t * a.cos(), y + 0.3 * t * a.sin() - ph * 0.95 * t, (0.026 - 0.012 * ph) * t, ICE, bell(ph));
            }
        }
        CINDERS => {
            blob(&mut p, x, y - 0.4 * t, 0.5 * t, 0.6 * t, 0xFF7A30, 0.08);
            for i in 0..15u32 {
                let (ph, c) = cycle(now, i, 2300);
                let drift = 0.16 * t * (ph * 4.0 + i as f32).sin() * ph;
                let (ex, ey) = (x + (h(i, c) - 0.5) * 0.95 * t + drift, y - (0.05 + 1.45 * ph) * t);
                let flick = 0.8 + 0.2 * (ms * 0.02 + i as f32 * 2.3).sin();
                orb(&mut p, ex, ey, (0.034 - 0.018 * ph) * t, ramp(&FLAME, 0.15 + 0.75 * ph), flick * bell(ph.sqrt()));
            }
        }
        EMBERHEART => {
            fire_ring(&mut p, x, y, t, ms, true);
            wisps(&mut p, x, y, t, ms, true);
            for i in 0..9u32 {
                let (ph, c) = cycle(now, i, 1900);
                let a = h(i, c) * TAU;
                let d = 0.7 * t * (1.0 - 0.35 * ph);
                orb(&mut p, x + d * a.cos(), y + 0.3 * t * a.sin() - ph * 1.5 * t, (0.028 - 0.016 * ph) * t, ramp(&FLAME, 0.2 + 0.7 * ph), bell(ph.sqrt()));
            }
        }
        STARDUST => {
            for i in 0..8u32 {
                let (ph, c) = cycle(now, i, 2600);
                let k = bell(ph);
                let (sx, sy) = (x + (h(i, c) - 0.5) * 1.35 * t, y - (0.15 + h(i + 31, c) * 1.25 + 0.12 * ph) * t);
                star(&mut p, sx, sy, (0.09 + 0.08 * h(i + 7, c)) * t * k, STARS[(i % 3) as usize], k);
            }
            for i in 0..9u32 {
                let (ph, c) = cycle(now, i + 40, 3000);
                let sway = 0.08 * t * (ph * 5.0 + i as f32).sin();
                let (sx, sy) = (x + (h(i, c) - 0.5) * 1.2 * t + sway, y - (0.05 + 1.3 * ph) * t);
                orb(&mut p, sx, sy, 0.017 * t, if i % 2 == 0 { 0xE6D8FF } else { 0xFFE9A8 }, 0.85 * bell(ph));
            }
        }
        CONSTELLATION => {
            figure(&mut p, x, y, t, ms, true);
            falling_star(&mut p, x, y, t, cycle(now, 0, 3600));
        }
        _ => {}
    }
    let Some(skin) = w.skin else { return };
    match skin {
        SkinLook::Archmage => {
            // motes of frost spiralling up round him
            for i in 0..10u32 {
                let (ph, _) = cycle(now, i, 3000);
                let a = ph * TAU * 1.4 + i as f32 * TAU / 10.0;
                let depth = a.sin();
                let rad = (0.52 - 0.2 * ph) * t;
                let (mx, my) = (x + rad * a.cos(), y - (0.05 + 1.05 * ph) * t + 0.16 * t * depth);
                orb(&mut p, mx, my, (0.022 + 0.008 * depth) * t, ICE, bell(ph) * (0.55 + 0.45 * depth));
            }
            // his crown's cold light, and its points catching it
            let crown = y - 0.76 * t;
            blob(&mut p, x, crown, 0.32 * t, 0.2 * t, 0x8FD0FF, 0.24 + 0.08 * (ms * 0.003).sin());
            for i in 0..2u32 {
                let (ph, c) = cycle(now, i, 2000);
                let k = bell(ph);
                star(&mut p, x + (h(i, c) - 0.5) * 0.42 * t, crown - (0.02 + 0.12 * h(i + 5, c)) * t, 0.13 * t * k, ICE, k);
            }
        }
        SkinLook::Winterguard => {
            // a flurry blowing round him
            for i in 0..9u32 {
                let (ph, c) = cycle(now, i, 2400);
                let a = h(i, c) * TAU + ph * 2.6;
                let depth = a.sin();
                let rad = (0.5 + 0.12 * h(i + 3, c)) * t;
                let (sx, sy) = (x + rad * a.cos(), y - (0.95 - 0.85 * ph) * t + 0.18 * t * depth);
                let al = bell(ph).sqrt() * (0.5 + 0.5 * depth);
                if i % 3 == 0 {
                    crystal(&mut p, sx, sy, 0.05 * t, 0.11 * t, ph * 5.0, al);
                } else {
                    orb(&mut p, sx, sy, 0.018 * t, ICE, al);
                }
            }
            // his breath steaming from the helm, every couple of seconds
            let (ph, _) = cycle(now, 3, 2600);
            if ph < 0.5 {
                let k = ph / 0.5;
                for i in 0..3 {
                    let d = i as f32 * 0.05;
                    blob(&mut p, x + (0.06 + 0.14 * k + d) * t, y - (0.44 + 0.14 * k + 0.5 * d) * t, (0.07 + 0.1 * k) * t, (0.05 + 0.07 * k) * t, 0xF0F8FF, 0.32 * bell(k));
                }
            }
            // his eyes burning cold
            blob(&mut p, x, y - 0.53 * t, 0.22 * t, 0.08 * t, 0x60ECFF, 0.3 + 0.12 * (ms * 0.003).sin());
        }
        SkinLook::Aurora => {
            // the lights over her head: two curtains, one hung behind the other, rippling
            for (layer, (wide, lift, speed, al)) in [(0.92, 0.12, 0.0011, 0.34), (0.74, 0.0, 0.0017, 0.55)].into_iter().enumerate() {
                const N: usize = 18;
                let hung: Vec<([f32; 2], f32, u32, f32)> = (0..=N).map(|j| {
                    let arc = j as f32 / N as f32 * 2.0 - 1.0;
                    let fold = (arc * 5.0 + ms * speed + layer as f32 * 2.0).sin();
                    let at = [x + (arc * wide + 0.05 * fold) * t, y - (0.88 + lift + 0.12 * (1.0 - arc * arc) + 0.05 * (arc * 3.0 - ms * speed).sin()) * t];
                    let tall = (0.38 + 0.12 * (arc * 8.0 - ms * speed * 1.7).sin()) * t;
                    let c = ramp(&AURORA, (0.5 + 0.42 * arc + 0.06 * (ms * 0.0005).sin()).clamp(0.0, 1.0));
                    (at, tall, c, al * (1.0 - arc.abs().powi(3)) * (0.72 + 0.28 * fold))
                }).collect();
                veil(&mut p, &hung);
            }
            for i in 0..7u32 {
                let (ph, c) = cycle(now, i, 3000);
                let sway = 0.07 * t * (ph * 5.0 + i as f32).sin();
                let (mx, my) = (x + (h(i, c) - 0.5) * 1.3 * t + sway, y - (1.15 - 0.9 * ph) * t);
                orb(&mut p, mx, my, 0.02 * t, ramp(&AURORA, h(i + 7, c)), 0.9 * bell(ph));
            }
        }
        SkinLook::Ronin => {
            // the blade's heat rising beside him, embers off it
            for i in 0..7u32 {
                let (ph, c) = cycle(now, i, 1100);
                let ex = x + (0.36 + 0.06 * (ph * 7.0 + i as f32).sin()) * t;
                let ey = y - (0.35 + 0.35 * h(i, c) + 0.6 * ph) * t;
                mote(&mut p, ex, ey, (0.055 - 0.03 * ph) * t, ramp(&FIRE, ph), 0.9 * (1.0 - ph));
            }
            p.glow(x + 0.36 * t, y - 0.6 * t, 0.1 * t, 0.4 * t, 0xFF8A2A, 0.2 + 0.05 * (ms * 0.008).sin());
            // his eyes in the mask's shade
            p.glow(x, y - 0.53 * t, 0.2 * t, 0.06 * t, 0xFFC850, 0.28 + 0.1 * (ms * 0.004).sin());
        }
        SkinLook::Slagborn => {
            // smoke rolling off his shoulders
            for i in 0..6u32 {
                let (ph, c) = cycle(now, i, 2600);
                let side = if i % 2 == 0 { -1.0 } else { 1.0 };
                let sx = x + side * (0.26 + 0.1 * h(i, c) + 0.1 * ph) * t;
                p.glow(sx, y - (0.55 + 0.75 * ph) * t, (0.07 + 0.13 * ph) * t, (0.06 + 0.1 * ph) * t, 0x4A3E46, 0.4 * (ph * PI).sin());
            }
            // drops of slag flung off, falling in an arc
            for i in 0..5u32 {
                let (ph, c) = cycle(now, i, 1500);
                let dir = if h(i, c) < 0.5 { -1.0 } else { 1.0 };
                let sx = x + dir * (0.15 + (0.25 + 0.2 * h(i + 3, c)) * ph) * t;
                let sy = y - (0.55 + 0.9 * ph - 1.45 * ph * ph) * t;
                mote(&mut p, sx, sy, 0.045 * t, ramp(&FIRE, ph), 1.0 - ph * ph);
            }
            p.glow(x, y - 0.4 * t, 0.16 * t, 0.14 * t, 0xFFA030, 0.22 + 0.12 * (ms * 0.0022).sin());
        }
        SkinLook::Pyreheart => {
            // his heart beating, the light going out through the coat
            let beat = heartbeat(ms);
            let hy = y - 0.36 * t;
            p.glow(x, hy, (0.2 + 0.22 * beat) * t, (0.18 + 0.2 * beat) * t, 0xFF7A28, 0.35 + 0.35 * beat);
            p.glow(x, hy, 0.09 * t, 0.08 * t, 0xFFF2C0, 0.4 + 0.5 * beat);
            let (ph, _) = ((ms / 1400.0).fract(), 0);
            if ph > 0.05 && ph < 0.65 {
                let k = (ph - 0.05) / 0.6;
                p.band(x, hy, (0.15 + 0.6 * k) * t, (0.13 + 0.5 * k) * t, 0.95, 1.0, 0.0, TAU, 0xFFB040, 0.3 * (1.0 - k));
            }
            // his hair burning up into sparks
            for i in 0..10u32 {
                let (ph, c) = cycle(now, i, 1200);
                let ex = x + ((h(i, c) - 0.5) * 0.5 + 0.06 * (ph * 8.0 + i as f32).sin()) * t;
                mote(&mut p, ex, y - (0.72 + 0.6 * ph) * t, (0.065 - 0.04 * ph) * t, ramp(&FIRE, ph), 0.9 * (1.0 - ph));
            }
            p.glow(x, y - 0.74 * t, 0.3 * t, 0.2 * t, 0xFF8A2A, 0.2);
        }
        SkinLook::Phoenix => {
            fire_ring(&mut p, x, y, 0.8 * t, ms, true);
            // feathers falling, burning away
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 2800);
                let sway = (ph * 8.0 + i as f32).sin();
                let fx = x + ((h(i, c) - 0.5) * 1.5 + 0.08 * sway) * t;
                let fy = y - (1.2 - 1.1 * ph) * t;
                let k = (ph * 5.0).min(1.0) * (1.0 - ph);
                p.diamond(fx, fy, 0.05 * t, 0.13 * t, sway * 0.9, ramp(&FIRE, ph), 0xFFF2A0, 0.95 * k);
            }
            p.glow(x, y - 0.76 * t, 0.2 * t, 0.13 * t, 0xFFD24A, 0.4 + 0.1 * (ms * 0.004).sin());
        }
        SkinLook::Stargazer => {
            // three planets on their rounds, the far side of each behind them
            for (i, (rgb, rad, size, speed)) in [(0xFF9A6A, 0.5, 0.055, 0.0016), (0x7FD8FF, 0.66, 0.07, 0.0011), (0xFFE08A, 0.82, 0.06, 0.0007)].into_iter().enumerate() {
                let a = ms * speed + i as f32 * 2.1;
                let depth = a.sin();
                let (px, py) = (x + rad * t * a.cos(), y - 0.55 * t + 0.24 * rad * t * depth);
                let al = if depth > -0.3 { 1.0 } else { 0.35 };
                p.glow(px, py, 2.2 * size * t, 2.2 * size * t, rgb, 0.35 * al);
                p.band(px, py, size * t, size * t, 0.0, 1.0, 0.0, TAU, rgb, 0.95 * al);
                mote(&mut p, px - 0.3 * size * t, py - 0.3 * size * t, 0.5 * size * t, 0xFFFFFF, 0.7 * al);
                if i == 2 {
                    p.band(px, py, 1.9 * size * t, 0.6 * size * t, 0.8, 1.0, 0.0, TAU, 0xFFF4D0, 0.8 * al);
                }
            }
            let tw = (ms * 0.003).sin().max(0.0);
            glint(&mut p, x + 0.33 * t, y - 0.74 * t, 0.09 * t * tw, 0xFFF4B4, tw);
        }
        SkinLook::Voidstep => {
            // stardust falling away from them where their feet should be, and drawn back
            for i in 0..12u32 {
                let (ph, c) = cycle(now, i, 1700);
                let a = h(i, c) * TAU;
                let d = (0.12 + 0.3 * (ph * PI).sin()) * t;
                let c1 = if i % 3 == 0 { 0xFFFFFF } else if i % 3 == 1 { 0xB98CFF } else { 0xFF8AE0 };
                mote(&mut p, x + d * a.cos(), y - (0.02 + 0.22 * h(i + 5, c)) * t + 0.3 * d * a.sin(), 0.04 * t, c1, (ph * PI).sin());
            }
            // the two stars in the hood
            p.glow(x, y - 0.53 * t, 0.2 * t, 0.07 * t, 0x8CE8FF, 0.3 + 0.12 * (ms * 0.004).sin());
            let (ph, c) = cycle(now, 2, 2600);
            if ph < 0.3 {
                let k = (ph / 0.3 * PI).sin();
                glint(&mut p, x + (h(c, 1) - 0.5) * 0.7 * t, y - (0.4 + 0.6 * h(c, 2)) * t, 0.1 * t * k, 0xFFC8F4, k);
            }
        }
        SkinLook::Moonlit => {
            // the crescent moon over her, its halo
            let (mx, my) = (x, y - (1.32 + 0.03 * (ms * 0.0015).sin()) * t);
            p.glow(mx, my, 0.5 * t, 0.46 * t, 0x20347C, 0.7);
            p.glow(mx, my, 0.3 * t, 0.3 * t, 0xC8D8FF, 0.45);
            let n = 14;
            let edge = |k: f32, inner: bool| {
                let a = -2.1 + 4.2 * k;
                let r = 0.2 * t;
                let cut = if inner { 0.185 * t * (a * 0.75).cos().max(0.0) } else { 0.0 };
                [mx - r * a.cos() + cut, my + r * a.sin()]
            };
            for i in 0..n {
                let (k0, k1) = (i as f32 / n as f32, (i + 1) as f32 / n as f32);
                p.tri([edge(k0, false), edge(k1, false), edge(k1, true)], 0xFFF8E0, 0.95);
                p.tri([edge(k0, false), edge(k1, true), edge(k0, true)], 0xFFF8E0, 0.95);
            }
            // moonbeams, and silver dust turning in them
            for i in 0..4 {
                let k = (ms * 0.0009 + i as f32 * 1.6).sin();
                p.curtain(x + (i as f32 - 1.5) * 0.24 * t + 0.04 * t * k, y, 0.13 * t, 1.25 * t, 0xDCE6FF, 0.24 + 0.1 * k);
            }
            for i in 0..8u32 {
                let (ph, c) = cycle(now, i, 3000);
                let dx = (h(i, c) - 0.5) * 1.1 * t + 0.06 * t * (ph * 6.0).sin();
                glint(&mut p, x + dx, y - (1.1 - 1.0 * ph) * t, 0.035 * t, 0xFFFFFF, 0.85 * (ph * PI).sin());
            }
        }
        SkinLook::Constellation => {
            // a wheel of seven stars behind it, joined in a figure, turning slowly
            let spin = ms * 0.00035;
            let at = |i: usize| {
                let i = i % 7;
                let a = spin + i as f32 * TAU / 7.0;
                let d = (0.72 + 0.1 * ((i * 3) % 4) as f32 / 3.0) * t;
                [x + d * a.cos(), y - 0.62 * t + 0.8 * d * a.sin()]
            };
            for i in 0..7 {
                let glint = 0.3 + 0.25 * (ms * 0.002 + i as f32).sin();
                p.line(at(i), at(i + 1), 0.06 * t, 0x2A1A80, 0.35);
                p.line(at(i), at(i + 1), 0.024 * t, 0xA8B4FF, 0.35 + glint);
                p.line(at(i), at(i + 3), 0.014 * t, 0x8C6CF0, 0.35);
            }
            for i in 0..7 {
                let s = at(i);
                let tw = 0.6 + 0.4 * (ms * 0.003 + i as f32 * 1.7).sin();
                p.glow(s[0], s[1], 0.15 * t, 0.15 * t, 0x3A24A8, 0.75);
                glint(&mut p, s[0], s[1], 0.12 * t * tw, if i % 3 == 0 { 0xFFF0B0 } else { 0xFFFFFF }, tw);
            }
            // its own stars, coming and going inside it
            for i in 0..6u32 {
                let (ph, c) = cycle(now, i, 1900);
                let k = (ph * PI).sin();
                glint(&mut p, x + (h(i, c) - 0.5) * 0.45 * t, y - (0.15 + 0.75 * h(i + 4, c)) * t, 0.045 * t * k, 0xFFFFFF, 0.9 * k);
            }
            // a star falling past
            let (ph, c) = cycle(now, 5, 3600);
            if ph < 0.22 {
                let k = ph / 0.22;
                let dir = if h(c, 7) < 0.5 { 1.0 } else { -1.0 };
                let (sx, sy) = (x - dir * (0.9 - 1.7 * k) * t, y - (1.6 - 0.9 * k) * t);
                p.line([sx, sy], [sx - dir * 0.45 * t * (1.0 - k), sy - 0.24 * t * (1.0 - k)], 0.035 * t, 0xE6D8FF, 0.8 * (1.0 - k));
                glint(&mut p, sx, sy, 0.08 * t, 0xFFFFFF, 1.0 - k);
            }
        }
        SkinLook::Oracle => {
            // bubbles rising round them, wobbling
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 2800);
                let k = (ph * PI).sin();
                let bx = x + (h(i, c) - 0.5) * 0.7 * t + 0.035 * t * (ph * 9.0 + i as f32).sin();
                let by = y - (0.2 + 0.8 * ph) * t;
                let size = (0.045 + 0.025 * h(i + 4, c)) * t;
                p.band(bx, by, size, size, 0.6, 1.0, 0.0, TAU, 0xBFF8F0, 0.45 * k);
                p.dot(bx - 0.3 * size, by - 0.3 * size, 0.3 * size, 0xFFFFFF, 0.7 * k);
            }
        }
        SkinLook::Warden => {
            // now and then a leaf falls from the antlers, swaying
            for i in 0..2u32 {
                let (ph, c) = cycle(now, i * 3, 3400);
                if h(i, c) < 0.35 {
                    continue;
                }
                let side = if (i + c) % 2 == 0 { -1.0 } else { 1.0 };
                let sway = (ph * 7.0 + i as f32).sin();
                let lx = x + side * (0.25 + 0.15 * ph) * t + 0.08 * t * sway;
                let ly = y - (0.82 - 0.8 * ph) * t;
                let fade = (ph * 6.0).min(1.0) * ((1.0 - ph) * 4.0).min(1.0);
                let c1 = if h(i + 9, c) < 0.5 { 0xE8482A } else { 0xF0B030 };
                p.diamond(lx, ly, 0.05 * t, 0.085 * t, sway * 0.9, c1, mix(c1, 0xFFFFFF, 0.3), 0.9 * fade);
            }
        }
        SkinLook::Moonbloom => {
            // motes of moonlight drifting up
            for i in 0..3u32 {
                let (ph, c) = cycle(now, i, 3200);
                let k = (ph * PI).sin();
                let mx = x + (h(i, c) - 0.5) * 0.8 * t;
                let my = y - (0.1 + 0.9 * ph) * t;
                p.glow(mx, my, 0.05 * t, 0.05 * t, 0xD8C8FF, 0.5 * k);
                p.dot(mx, my, 0.022 * t, 0xFFFFFF, 0.8 * k);
            }
        }
        SkinLook::Hermit => {
            // three fireflies wandering round, blinking
            for i in 0..3u32 {
                let a = ms * 0.0006 * (1.0 + 0.35 * i as f32) + i as f32 * 2.1;
                let fx = x + 0.48 * t * a.cos() * (0.8 + 0.2 * (a * 1.3).sin());
                let fy = y - (0.45 + 0.22 * (a * 1.7).sin()) * t + 0.1 * t * a.sin();
                let blink = (0.5 + 0.5 * (ms * 0.005 + i as f32 * 2.3).sin()).powi(3);
                p.glow(fx, fy, 0.09 * t, 0.09 * t, 0xFFE070, 0.45 * blink);
                p.dot(fx, fy, 0.03 * t, 0xFFF8C0, 0.3 + 0.7 * blink);
            }
        }
        SkinLook::Archdruid => {
            // its eyes glowing in the skull
            p.glow(x + 0.02 * t, y - 0.7 * t, 0.13 * t, 0.06 * t, 0x96FFA0, 0.22 + 0.08 * (ms * 0.003).sin());
            // leaves circling slowly round it, dimmer passing behind
            for i in 0..3u32 {
                let a = ms * 0.0008 + i as f32 * TAU / 3.0;
                let depth = a.sin();
                let lx = x + 0.5 * t * a.cos();
                let ly = y - (0.42 + 0.06 * (a * 2.0).sin()) * t + 0.12 * t * depth;
                let c1 = if i == 1 { 0xF0B030 } else { 0x8CE07A };
                p.diamond(lx, ly, 0.05 * t, 0.09 * t, a * 1.5, c1, mix(c1, 0xFFFFFF, 0.35), 0.35 + 0.45 * depth.max(0.0));
            }
        }
        SkinLook::Lotus => {
            // petals drifting down round them, swaying
            for i in 0..3u32 {
                let (ph, c) = cycle(now, i * 5, 3000);
                let side = if (i + c) % 2 == 0 { -1.0 } else { 1.0 };
                let sway = (ph * 6.0 + i as f32 * 2.0).sin();
                let lx = x + side * (0.2 + 0.25 * h(i, c)) * t + 0.08 * t * sway;
                let ly = y - (0.95 - 0.9 * ph) * t;
                let fade = (ph * 5.0).min(1.0) * ((1.0 - ph) * 4.0).min(1.0);
                p.diamond(lx, ly, 0.06 * t, 0.04 * t, sway * 0.7, 0xFF9AC8, 0xFFE0EE, 0.85 * fade);
            }
        }
        SkinLook::Storm => {
            // lightning jumping from fist to fist over their head, now and then
            let (ph, c) = cycle(now, 2, 900);
            let (l, r) = ([x - 0.3 * t, y - 0.36 * t], [x + 0.3 * t, y - 0.36 * t]);
            if ph < 0.3 {
                let k = 1.0 - ph / 0.3;
                let mut prev = l;
                for j in 1..=6u32 {
                    let f = j as f32 / 6.0;
                    let arch = (f * PI).sin() * 0.45 * t;
                    let jit = (h(j, c) - 0.5) * 0.12 * t;
                    let pt = if j == 6 { r } else { [l[0] + (r[0] - l[0]) * f + jit, l[1] - arch + jit * 0.5] };
                    p.line(prev, pt, 0.035 * t, 0x8AF0FF, 0.9 * k);
                    p.line(prev, pt, 0.014 * t, 0xFFFFFF, k);
                    prev = pt;
                }
            }
            // sparks crackling at each fist
            for (i, f) in [l, r].iter().enumerate() {
                let tw = h(i as u32, (now / 80) as u32);
                p.glow(f[0], f[1], 0.12 * t, 0.12 * t, 0x60C8FF, 0.3 + 0.3 * tw);
                p.twinkle(f[0] + (tw - 0.5) * 0.08 * t, f[1] - tw * 0.06 * t, 0.06 * t * tw, 0xC0F4FF, tw);
            }
        }
        SkinLook::Ember => {
            // flames licking up from their fists
            for (s, side) in [(0u32, -1.0f32), (1, 1.0)] {
                let (fx, fy) = (x + side * 0.3 * t, y - 0.34 * t);
                p.glow(fx, fy, 0.14 * t, 0.14 * t, 0xFF8030, 0.4);
                for k in 0..6u32 {
                    let (ph, c) = cycle(now, s * 11 + k, 520);
                    let dx = (h(k + s * 7, c) - 0.5) * 0.1 * t;
                    p.dot(fx + dx * (1.0 + ph), fy - ph * 0.3 * t, (0.07 - 0.05 * ph) * t, ramp(&FIRE, ph), 1.0 - ph);
                }
            }
            // embers rising off them
            for i in 0..6u32 {
                let (ph, c) = cycle(now, i, 1800);
                let fx = x + (h(i, c) - 0.5) * 0.8 * t + 0.08 * t * (ph * 5.0 + i as f32).sin();
                p.dot(fx, y - (0.2 + 1.1 * ph) * t, 0.035 * t, ramp(&FIRE, 0.2 + 0.6 * ph), 1.0 - ph);
            }
        }
        SkinLook::Jade => {
            // bamboo leaves drifting past
            for i in 0..2u32 {
                let (ph, c) = cycle(now, i * 7, 3600);
                if h(i, c) < 0.3 {
                    continue;
                }
                let dir = if (i + c) % 2 == 0 { -1.0 } else { 1.0 };
                let sway = (ph * 5.0 + i as f32).sin();
                let lx = x + dir * (0.55 - 1.1 * ph) * t;
                let ly = y - (0.9 - 0.6 * ph) * t + 0.06 * t * sway;
                let fade = (ph * 5.0).min(1.0) * ((1.0 - ph) * 5.0).min(1.0);
                p.diamond(lx, ly, 0.03 * t, 0.11 * t, 1.2 * dir + sway * 0.4, 0x5AC878, 0xB8F0C8, 0.85 * fade);
            }
        }
        SkinLook::Grandmaster => {
            // its eyes glowing sky blue
            p.glow(x + 0.02 * t, y - 0.66 * t, 0.13 * t, 0.05 * t, 0xAAF0FF, 0.25 + 0.1 * (ms * 0.003).sin());
            // golden beads circling behind its head, brighter passing in front
            for i in 0..8 {
                let a = ms * 0.0011 + i as f32 * TAU / 8.0;
                let depth = a.sin();
                let (bx, by) = (x + 0.36 * t * a.cos(), y - 0.8 * t + 0.08 * t * depth);
                let near = 0.35 + 0.65 * (depth * 0.5 + 0.5);
                p.glow(bx, by, 0.07 * t, 0.07 * t, 0xFFD86A, 0.4 * near);
                p.dot(bx, by, 0.045 * t, if i % 4 == 0 { 0xFFFFFF } else { 0xFFD86A }, near);
            }
            // its palms glowing with chi, breathing
            let breath = 0.5 + 0.5 * (ms * 0.0025).sin();
            for side in [-1.0f32, 1.0] {
                p.glow(x + side * 0.3 * t, y - 0.32 * t, 0.1 * t, 0.1 * t, 0xFFE9A0, 0.2 + 0.25 * breath);
            }
        }
        SkinLook::Avatar => {
            // the wheel of palms behind it, turning: brightest over its head, faint where it
            // passes behind the body
            let (cx, cy, rad) = (x, y - 0.72 * t, 0.62 * t);
            let spin = ms * 0.0006;
            for i in 0..10 {
                let a = spin + i as f32 * TAU / 10.0;
                let (px, py) = (cx + rad * a.cos(), cy + rad * a.sin());
                let over = (-a.sin() * 0.5 + 0.5).powf(0.7);
                let al = 0.2 + 0.7 * over;
                p.glow(px, py, 0.11 * t, 0.11 * t, 0xFFC850, 0.35 * al);
                // the palm: its heel toward the wheel's heart, three fingers out
                let (ux, uy) = (a.cos(), a.sin());
                let (vx, vy) = (-uy, ux);
                p.dot(px, py, 0.05 * t, 0xFFD86A, al);
                for f in [-1.0f32, 0.0, 1.0] {
                    let base = [px + vx * f * 0.025 * t, py + vy * f * 0.025 * t];
                    let len = if f == 0.0 { 0.09 } else { 0.075 } * t;
                    p.line(base, [base[0] + ux * len, base[1] + uy * len], 0.022 * t, 0xFFF0B8, al);
                }
                if i % 5 == 0 {
                    p.dot(px, py, 0.022 * t, 0xFFFFFF, al);
                }
            }
            // the third eye's light, opening and closing
            let open = 0.5 + 0.5 * (ms * 0.0018).sin();
            p.glow(x + 0.02 * t, y - 0.8 * t, 0.12 * t, 0.06 * t, 0x82F4FF, 0.2 + 0.3 * open);
            p.dot(x + 0.02 * t, y - 0.8 * t, 0.022 * t, 0xFFFFFF, 0.5 + 0.5 * open);
            // chi rising off its raised hands
            for side in [-1.0f32, 1.0] {
                p.glow(x + side * 0.34 * t, y - 0.93 * t, 0.09 * t, 0.09 * t, 0xFFE9A0, 0.3 + 0.2 * open);
                for i in 0..3u32 {
                    let (ph, c) = cycle(now, i + if side > 0.0 { 3 } else { 0 }, 1400);
                    let dx = (h(i, c) - 0.5) * 0.14 * t;
                    p.dot(x + side * 0.34 * t + dx, y - (0.95 + 0.4 * ph) * t, 0.03 * t * (1.0 - ph), 0xFFD86A, (ph * PI).sin());
                }
            }
        }
        SkinLook::Pharaoh => {
            // sand drifting past on the wind
            for i in 0..5u32 {
                let (ph, c) = cycle(now, i, 2600);
                let sx = x + (0.6 - 1.2 * ph) * t;
                let sy = y - (0.1 + 0.7 * h(i, c)) * t + 0.04 * t * (ph * 8.0 + i as f32).sin();
                p.dot(sx, sy, 0.02 * t, 0xE8C878, 0.6 * (ph * PI).sin());
            }
        }
        SkinLook::Frost => {
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 3000);
                let fx = x + (h(i, c) - 0.5) * 1.0 * t + 0.05 * t * (ph * 6.0 + i as f32).sin();
                let fy = y - (1.2 - 1.15 * ph) * t;
                p.dot(fx, fy, 0.028 * t, 0xEAF8FF, 0.75 * (ph * PI).sin());
            }
        }
        SkinLook::Usurper => {
            // smoke curling up off it
            for i in 0..3u32 {
                let (ph, c) = cycle(now, i, 2600);
                let sx = x + (h(i, c) - 0.5) * 0.5 * t + 0.08 * t * (ph * 4.0 + i as f32).sin();
                let sy = y - (0.2 + 0.8 * ph) * t;
                p.glow(sx, sy, (0.06 + 0.07 * ph) * t, (0.06 + 0.07 * ph) * t, 0x5A4858, 0.2 * (ph * PI).sin());
            }
            // the eyes smouldering
            p.glow(x + 0.03 * t, y - 0.68 * t, 0.09 * t, 0.035 * t, 0xFF2030, 0.15 + 0.1 * (ms * 0.004).sin().abs());
        }
        SkinLook::Hollow => {
            // its eyes burning cold in the empty helm, a wisp trailing off now and then
            let flick = 0.5 + 0.5 * (ms * 0.004).sin();
            p.glow(x + 0.03 * t, y - 0.68 * t, 0.09 * t, 0.035 * t, 0x7AD8FF, 0.18 + 0.12 * flick);
            let (ph, _) = cycle(now, 5, 2600);
            if ph < 0.6 {
                let k = ph / 0.6;
                p.glow(x + (0.03 - 0.12 * k) * t, y - (0.7 + 0.25 * k) * t, 0.045 * t, 0.045 * t, 0x9AE4FF, 0.3 * (1.0 - k));
            }
        }
        SkinLook::Eclipse => {
            // the black sun's corona breathing round the emblem on its chest, a few motes of light drawn in
            let breath = 0.5 + 0.5 * (ms * 0.0012).sin();
            let (cx, cy) = (x, y - 0.45 * t);
            p.band(cx, cy, 0.17 * t, 0.17 * t, 0.7, 1.0, 0.0, TAU, 0xFFF0C8, 0.1 + 0.1 * breath);
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 2400);
                let a = h(i, c) * TAU;
                let d = (0.5 - 0.3 * ph) * t;
                p.dot(cx + d * a.cos(), cy + d * a.sin(), 0.02 * t, 0xFFF4D8, 0.6 * (ph * PI).sin());
            }
        }
        SkinLook::Plague => {
            // fumes curling up from the hem, thinning as they go
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 2600);
                let fx = x + (h(i, c) - 0.5) * 0.7 * t + 0.08 * t * (ph * 5.0 + i as f32).sin();
                let r = (0.05 + 0.09 * ph) * t;
                p.glow(fx, y - (0.05 + 0.75 * ph) * t, r, r, 0x60E060, 0.3 * (ph * PI).sin());
            }
        }
        SkinLook::Bride => {
            // a rose petal now and then falling, turning over
            for i in 0..3u32 {
                let (ph, c) = cycle(now, i * 3 + 2, 3200);
                let turn = (ph * 8.0 + i as f32 * 2.0).sin();
                let fx = x + (h(i, c) - 0.5) * 1.0 * t + 0.1 * t * turn;
                let fy = y - (1.1 - 1.08 * ph) * t;
                let (w, k) = (0.045 * t, 0.03 * t * (0.35 + 0.65 * turn.abs()));
                let al = 0.9 * (ph * PI).sin();
                p.tri([[fx - w, fy], [fx, fy - k], [fx + w, fy]], 0xE83058, al);
                p.tri([[fx - w, fy], [fx, fy + k], [fx + w, fy]], 0xA01838, al);
            }
        }
        SkinLook::Gravedigger => {
            // the lantern itself, and dust turning in its light
            let f = 0.3 + 0.05 * (ms * 0.007).sin();
            p.glow(x + 0.18 * t, y - 0.25 * t, 0.16 * t, 0.16 * t, 0xFFD070, f);
            for i in 0..3u32 {
                let (ph, c) = cycle(now, i, 3400);
                let mx = x + (h(i, c) - 0.5) * 0.9 * t;
                p.dot(mx + 0.05 * t * (ph * 4.0).sin(), y - (0.2 + 0.6 * ph) * t, 0.013 * t, 0xFFE8B0, 0.6 * (ph * PI).sin());
            }
        }
        SkinLook::Moonmoth => {
            // silver dust coming down off the wings
            for i in 0..5u32 {
                let (ph, c) = cycle(now, i, 2400);
                let mx = x + (h(i, c) - 0.5) * 1.0 * t;
                p.dot(mx + 0.04 * t * (ph * 6.0).sin(), y - (0.8 - 0.75 * ph) * t, 0.016 * t, 0xF0FFF4, 0.75 * (ph * PI).sin());
            }
            // and a little moth of its own kind, beating round it
            let a = ms * 0.0014;
            let (bx, by) = (x + 0.55 * t * a.cos(), y - 0.65 * t + 0.16 * t * a.sin() + 0.04 * t * (ms * 0.006).sin());
            let beat = 0.35 + 0.65 * (ms * 0.02).sin().abs();
            let near = if a.sin() > 0.0 { 0.95 } else { 0.5 };
            let (w, k) = (0.075 * t * beat, 0.055 * t);
            for s in [-1.0, 1.0] {
                p.tri([[bx, by], [bx + s * w, by - k], [bx + s * w * 0.8, by + k * 0.4]], 0xA8F0C0, near);
                p.tri([[bx, by], [bx + s * w * 0.8, by + k * 0.4], [bx + s * w * 0.45, by + k]], 0x60C098, near);
            }
            p.dot(bx, by, 0.014 * t, 0xFFFFFF, near);
        }
        SkinLook::Soulreaver => {
            // souls rising out of the cracks
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 2600);
                let sx = x + (h(i, c) - 0.5) * 1.1 * t + 0.05 * t * (ph * 6.0 + i as f32).sin();
                let sy = y - 0.95 * ph * t;
                let al = (ph * PI).sin();
                p.glow(sx, sy, 0.06 * t, 0.09 * t, 0x50F0B0, 0.45 * al);
                p.dot(sx, sy, 0.018 * t, 0xE0FFF0, 0.8 * al);
            }
            // three it has taken, circling it with their tails behind them
            for i in 0..3u32 {
                let a = ms * 0.0016 + i as f32 * TAU / 3.0;
                let at = |a: f32| [x + 0.62 * t * a.cos(), y - 0.5 * t + 0.2 * t * a.sin()];
                let near = if a.sin() > 0.0 { 1.0 } else { 0.45 };
                for k in (0..5).rev() {
                    let [tx, ty] = at(a - 0.13 * k as f32);
                    let fade = 1.0 - k as f32 / 5.0;
                    p.dot(tx, ty, (0.018 + 0.026 * fade) * t, if k == 0 { 0xE8FFF4 } else { 0x58F0B4 }, 0.85 * near * fade);
                }
                let [hx, hy] = at(a);
                p.glow(hx, hy, 0.12 * t, 0.12 * t, 0x40E0A0, 0.4 * near);
            }
        }
        SkinLook::Hammerhead => {}
        SkinLook::Tiger | SkinLook::Megalodon => {
            // bubbles rising off it, wobbling, bursting at the top
            let n = if w.skin == Some(SkinLook::Megalodon) { 6 } else { 4 };
            for i in 0..n {
                let (ph, c) = cycle(now, i, 2200);
                let bx = x + (h(i, c) - 0.5) * 0.8 * t + 0.04 * t * (ph * 9.0 + i as f32).sin();
                let by = y - (0.15 + 1.0 * ph) * t;
                let s = (0.03 + 0.02 * h(i + 9, c)) * t;
                p.band(bx, by, s, s, 0.6, 1.0, 0.0, TAU, 0xE8F6FF, 0.55 * (ph * PI).sin());
                p.dot(bx - 0.3 * s, by - 0.3 * s, 0.3 * s, 0xFFFFFF, 0.7 * (ph * PI).sin());
            }
        }
        SkinLook::Lantern => {
            // its spots glowing on and off, and motes of blue light drifting up off it
            for i in 0..4u32 {
                let (ox, oy) = ([-0.12, 0.1, -0.04, 0.14][i as usize], [0.35, 0.45, 0.6, 0.7][i as usize]);
                let on = 0.5 + 0.5 * (ms * 0.003 + i as f32 * 1.9).sin();
                p.glow(x + ox * t, y - oy * t, 0.07 * t, 0.07 * t, 0x50D8FF, 0.35 * on);
            }
            for i in 0..5u32 {
                let (ph, c) = cycle(now, i, 3000);
                let mx = x + (h(i, c) - 0.5) * 1.0 * t + 0.06 * t * (ph * 5.0 + i as f32).sin();
                let my = y - (0.3 + 1.1 * ph) * t;
                p.glow(mx, my, 0.05 * t, 0.05 * t, 0x80F0FF, 0.6 * (ph * PI).sin());
            }
        }
        SkinLook::Whale => {
            // little pilot fish keeping it company, circling at its middle
            for i in 0..3u32 {
                let a = ms * 0.0013 + i as f32 * TAU / 3.0;
                let (fx, fy) = (x + 0.55 * t * a.cos(), y - 0.4 * t + 0.18 * t * a.sin());
                let dir = if a.sin() >= 0.0 { -1.0 } else { 1.0 };
                let near = if a.sin() > 0.0 { 1.0 } else { 0.5 };
                let s = 0.05 * t;
                p.tri([[fx + dir * s * 1.2, fy], [fx - dir * s * 0.4, fy - s * 0.5], [fx - dir * s * 0.4, fy + s * 0.5]], 0xD8E8F0, 0.85 * near);
                p.tri([[fx - dir * s * 0.4, fy], [fx - dir * s * 1.1, fy - s * 0.45], [fx - dir * s * 1.1, fy + s * 0.45]], 0x5C7890, 0.85 * near);
            }
        }
        SkinLook::Herald => {
            // motes of dawn light drifting up round her
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 2800);
                let mx = x + (h(i, c) - 0.5) * 0.9 * t + 0.05 * t * (ph * 5.0 + i as f32).sin();
                let my = y - (0.2 + 1.0 * ph) * t;
                p.glow(mx, my, 0.05 * t, 0.05 * t, 0xFFC890, 0.5 * (ph * PI).sin());
                p.dot(mx, my, 0.016 * t, 0xFFF4E0, 0.8 * (ph * PI).sin());
            }
        }
        SkinLook::Raven => {
            // a black feather now and then drifting down, swaying as it falls
            for i in 0..2u32 {
                let (ph, c) = cycle(now, i * 3 + 1, 3400);
                let sway = (ph * 7.0 + i as f32).sin();
                let fx = x + (h(i, c) - 0.5) * 1.0 * t + 0.12 * t * sway;
                let fy = y - (1.15 - 1.1 * ph) * t;
                let a = 0.5 * sway;
                let (ux, uy) = (a.cos() * 0.08 * t, a.sin() * 0.08 * t);
                let al = 0.85 * (ph * PI).sin();
                p.tri([[fx - ux, fy - uy], [fx + ux, fy + uy], [fx - uy * 0.35, fy + ux * 0.35]], 0x1C1C28, al);
                p.line([fx - ux, fy - uy], [fx + ux, fy + uy], 0.012 * t, 0x5A5C78, al);
            }
        }
        SkinLook::Valkyrie => {
            // a spark now and then jumping off her helm's wings
            for i in 0..2u32 {
                let (ph, c) = cycle(now, i * 5 + 2, 1500);
                if ph > 0.25 {
                    continue;
                }
                let side = if i == 0 { -1.0 } else { 1.0 };
                let (sx, sy) = (x + side * 0.28 * t, y - 0.95 * t);
                let k = ph / 0.25;
                let a = -PI / 2.0 + side * (0.4 + 0.8 * h(i, c));
                let mid = [sx + 0.08 * t * a.cos() + 0.03 * t, sy + 0.08 * t * a.sin()];
                let end = [sx + 0.18 * t * a.cos(), sy + 0.18 * t * a.sin()];
                p.line([sx, sy], mid, 0.014 * t, 0xE8FCFF, 1.0 - k);
                p.line(mid, end, 0.014 * t, 0x80E8FF, 1.0 - k);
                p.glow(sx, sy, 0.06 * t, 0.06 * t, 0x80E8FF, 0.4 * (1.0 - k));
            }
        }
        SkinLook::Seraph => {
            // motes of violet drawn into the dark of its hood, and its one eye's light
            let (cx, cy) = (x + 0.02 * t, y - 0.68 * t);
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 2600);
                let a = h(i, c) * TAU;
                let d = (0.55 - 0.45 * ph) * t;
                p.dot(cx + d * a.cos(), cy + d * a.sin(), 0.02 * t, 0xD8A8FF, 0.7 * (ph * PI).sin());
            }
            p.glow(cx, cy, 0.08 * t, 0.04 * t, 0xC070FF, 0.2 + 0.12 * (ms * 0.003).sin().abs());
        }
        SkinLook::Sovereign => {
            // embers rising off her wingtips, gold turning to flame
            for side in [-1.0f32, 1.0] {
                for i in 0..3u32 {
                    let (ph, c) = cycle(now, i + if side > 0.0 { 3 } else { 0 }, 1800);
                    let ex = x + side * (0.5 + 0.08 * h(i, c)) * t + 0.04 * t * (ph * 6.0 + i as f32).sin();
                    let ey = y - (0.55 + 0.6 * ph) * t;
                    let col = if ph < 0.5 { 0xFFE080 } else { 0xFF8A3C };
                    p.dot(ex, ey, 0.024 * t * (1.0 - 0.6 * ph), col, 0.8 * (ph * PI).sin());
                }
            }
        }
        SkinLook::Ashen => {
            // flakes of ash drifting up off the robe, swaying; one in four still an ember
            for i in 0..5u32 {
                let (ph, c) = cycle(now, i, 2600);
                let ax = x + (h(i, c) - 0.5) * 0.7 * t + 0.07 * t * (ph * 5.0 + i as f32).sin();
                let ay = y - (0.25 + 0.95 * ph) * t;
                let (col, size) = if i % 4 == 0 { (ramp(&FIRE, 0.3 + 0.6 * ph), 0.022) } else { (0x8C8894, 0.026) };
                p.dot(ax, ay, size * t * (1.0 - 0.4 * ph), col, 0.7 * (ph * PI).sin());
            }
        }
        SkinLook::Pactbinder => {
            // the sigil on his chest pulsing where the chains lock
            let pulse = 0.5 + 0.5 * (ms * 0.0025).sin();
            p.glow(x, y - 0.42 * t, 0.1 * t, 0.08 * t, 0xC478FF, 0.12 + 0.14 * pulse);
            // two bound wisps circling him, each trailing its chain of motes
            for i in 0..2u32 {
                let base = -ms * 0.0013 + i as f32 * PI;
                let bob = 0.05 * t * (ms * 0.003 + i as f32 * 2.0).sin();
                for k in 0..4u32 {
                    let a = base - k as f32 * 0.22;
                    let (wx, wy) = (x + 0.62 * t * a.cos(), y - 0.55 * t + 0.2 * t * a.sin() + bob);
                    if k == 0 {
                        p.glow(wx, wy, 0.09 * t, 0.09 * t, 0x9C5CFF, 0.35);
                        p.dot(wx, wy, 0.04 * t, 0xF0E0FF, 0.9);
                    } else {
                        p.dot(wx, wy, 0.018 * t, 0xB890FF, 0.5 - 0.12 * k as f32);
                    }
                }
            }
        }
        SkinLook::Minstrel => {
            // a rose petal now and then drifting down, rocking as it falls
            for i in 0..2u32 {
                let (ph, c) = cycle(now, i * 3 + 2, 3200);
                let sway = (ph * 6.0 + i as f32).sin();
                let fx = x + (h(i, c) - 0.5) * 0.9 * t + 0.1 * t * sway;
                let fy = y - (1.1 - 1.05 * ph) * t;
                p.diamond(fx, fy, 0.045 * t, 0.03 * t, 0.6 * sway, 0xC83C64, 0xF08CA8, 0.8 * (ph * PI).sin());
            }
        }
        SkinLook::Harlequin => {
            // confetti, red and white, tumbling down round them
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 2600);
                let fx = x + (h(i, c) - 0.5) * 1.0 * t + 0.05 * t * (ph * 9.0 + i as f32).sin();
                let fy = y - (1.15 - 1.1 * ph) * t;
                let spin = ph * 14.0 + i as f32;
                let (col, edge) = if i % 2 == 0 { (0xD02838, 0xFF6070) } else { (0xF4F0F0, 0xFFFFFF) };
                p.diamond(fx, fy, 0.035 * t * spin.cos().abs().max(0.25), 0.035 * t, 0.0, col, edge, 0.85 * (ph * PI).sin());
            }
        }
        SkinLook::Skald => {
            // sparks rising as off the fire in the hall
            for i in 0..4u32 {
                let (ph, c) = cycle(now, i, 1900);
                let sx = x + (h(i, c) - 0.5) * 0.7 * t + 0.08 * t * (ph * 5.0 + i as f32).sin() * ph;
                let sy = y - (0.1 + 1.1 * ph) * t;
                p.dot(sx, sy, (0.03 - 0.015 * ph) * t, ramp(&FIRE, ph), 0.85 * (1.0 - ph * ph));
            }
        }
        SkinLook::Phantom => {
            // two candle flames floating at its shoulders, bobbing out of step, flickering
            for (i, side) in [-1.0f32, 1.0].into_iter().enumerate() {
                let bob = 0.04 * t * (ms * 0.0022 + i as f32 * 2.3).sin();
                let (cx, cy) = (x + side * 0.42 * t, y - 0.75 * t + bob);
                let flick = 0.8 + 0.2 * (ms * 0.017 + i as f32 * 3.0).sin();
                p.glow(cx, cy, 0.1 * t, 0.1 * t, 0xA890FF, 0.22 * flick);
                p.tri([[cx - 0.025 * t, cy], [cx + 0.025 * t, cy], [cx + 0.008 * t * (ms * 0.01).sin(), cy - 0.09 * t * flick]], 0xC8B8FF, 0.85);
                p.dot(cx, cy - 0.01 * t, 0.018 * t, 0xFFFFFF, 0.9);
            }
        }
        SkinLook::Maestro => {
            // the tip of his lyre-bow glinting on the beat he keeps
            let k = (ms / 750.0).fract();
            let tw = (1.0 - k).powi(3);
            p.twinkle(x + 0.36 * t, y - 0.95 * t, 0.07 * t * (0.4 + tw), 0xFFE8A0, 0.3 + 0.6 * tw);
        }
        SkinLook::Breeze => {
            // a breath of wind passing, and a leaf on it
            for i in 0..2u32 {
                let (ph, c) = cycle(now, i, 3000);
                let way = if h(i + 5, c) < 0.5 { -1.0 } else { 1.0 };
                let at = |k: f32| [x + way * (k * 1.5 - 0.75) * t, y - (0.25 + 0.6 * h(i, c) + 0.06 * (k * 7.0).sin()) * t];
                let a = (ph * PI).sin();
                if i == 0 {
                    for s in 0..4 {
                        p.line(at((ph - 0.05 * s as f32).max(0.0)), at((ph - 0.05 * (s + 1) as f32).max(0.0)), 0.014 * t, 0xC8FFEC, a * (0.4 - 0.09 * s as f32));
                    }
                }
                let [lx, ly] = at(ph);
                p.diamond(lx, ly, 0.05 * t, 0.026 * t, ph * 8.0, 0x5CA848, 0xA8D870, 0.8 * a);
            }
        }
        SkinLook::Oni => {
            // dark smoke curling off them, its edge still red
            for i in 0..3u32 {
                let (ph, c) = cycle(now, i, 2300);
                let sx = x + (h(i, c) - 0.5) * 0.7 * t + 0.07 * t * (ph * 6.0 + i as f32 * 2.0).sin();
                let sy = y - (0.1 + 1.0 * ph) * t;
                p.glow(sx, sy, (0.07 + 0.08 * ph) * t, (0.06 + 0.07 * ph) * t, ramp(&[0xE02830, 0x401420, 0x18101C], ph), 0.45 * (1.0 - ph));
            }
        }
        SkinLook::Kitsune => {
            // two foxfires circling, small blue flames
            for i in 0..2 {
                let a = ms * 0.0011 + i as f32 * PI;
                let (cx, cy) = (x + 0.52 * t * a.cos(), y - 0.45 * t + 0.16 * t * a.sin() + 0.04 * t * (ms * 0.003 + i as f32).sin());
                let flick = 0.85 + 0.15 * (ms * 0.015 + i as f32 * 2.0).sin();
                p.glow(cx, cy, 0.11 * t, 0.11 * t, 0x60B8FF, 0.3 * flick);
                p.tri([[cx - 0.03 * t, cy], [cx + 0.03 * t, cy], [cx + 0.01 * t * (ms * 0.009).sin(), cy - 0.11 * t * flick]], 0x90D8FF, 0.85);
                p.dot(cx, cy - 0.01 * t, 0.024 * t, 0xFFFFFF, 0.9);
            }
        }
        SkinLook::Viper => {
            // a drop of venom falling off a blade
            let (ph, c) = cycle(now, 0, 2400);
            if ph < 0.5 {
                let k = ph * 2.0;
                let dx = x + (h(0, c) - 0.5) * 0.7 * t;
                p.diamond(dx, y - 0.6 * t * (1.0 - k * k), 0.018 * t, 0.034 * t, 0.0, 0x70D030, 0xD0FF80, 0.9 * (k * 6.0).min(1.0));
            }
        }
        SkinLook::Asura => {
            // now and then a glint runs off the edge of one of the blades behind him
            let (ph, c) = cycle(now, 0, 2100);
            if ph < 0.25 {
                let lean = ((h(0, c) * 3.0).floor() - 1.0) * 0.5;
                let k = 0.6 + 0.5 * ph * 4.0;
                p.twinkle(x + k * t * lean.sin(), y - 0.5 * t - (k - 0.05) * t * lean.cos(), 0.08 * t * (ph * 4.0 * PI).sin(), 0xFFE0E0, 0.9);
            }
        }
        SkinLook::WhiteStar => {
            // small stars rising off him from the ring, turning as they go
            for i in 0..5u32 {
                let (ph, c) = cycle(now, i, 2600);
                let sx = x + (h(i, c) - 0.5) * 1.05 * t;
                let sy = y - (0.1 + 1.0 * ph) * t;
                let a = (ph * PI).sin();
                p.glow(sx, sy, 0.07 * t, 0.07 * t, 0xFFE8B0, 0.35 * a);
                p.star(sx, sy, (0.028 + 0.02 * h(i + 9, c)) * t * (0.5 + 0.5 * a), 1.0, ph * 2.0 + i as f32, if i % 2 == 0 { 0xFFFFFF } else { 0xFFE080 }, 0.95 * a);
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn looks_by_name_and_steps_by_distance() {
        assert_eq!(SkinLook::named("aurora"), Some(SkinLook::Aurora));
        assert_eq!(SkinLook::named("nope"), None);
        assert_eq!(SkinLook::named("archdruid"), Some(SkinLook::Archdruid));
        assert!(SkinLook::Archdruid.sixteen() && SkinLook::Aurora.sixteen() && !SkinLook::Hermit.sixteen());
        assert_eq!(SkinLook::named("grandmaster"), Some(SkinLook::Grandmaster));
        assert!(SkinLook::Grandmaster.sixteen() && !SkinLook::Lotus.sixteen() && !SkinLook::Jade.sixteen());
        assert_eq!(SkinLook::named("avatar"), Some(SkinLook::Avatar));
        assert!(SkinLook::Avatar.sixteen());
        assert_eq!(SkinLook::named("eclipse"), Some(SkinLook::Eclipse));
        assert!(SkinLook::Eclipse.sixteen() && !SkinLook::Pharaoh.sixteen() && !SkinLook::Hollow.sixteen());
        assert_eq!(SkinLook::named("megalodon"), Some(SkinLook::Megalodon));
        assert!(SkinLook::Megalodon.sixteen() && !SkinLook::Hammerhead.sixteen() && !SkinLook::Whale.sixteen());
        assert_eq!(SkinLook::named("sovereign"), Some(SkinLook::Sovereign));
        assert_eq!(SkinLook::named("valkyrie"), Some(SkinLook::Valkyrie));
        assert!(SkinLook::Sovereign.sixteen() && !SkinLook::Herald.sixteen() && !SkinLook::Raven.sixteen() && !SkinLook::Seraph.sixteen());
        assert_eq!(SkinLook::named("ashen"), Some(SkinLook::Ashen));
        assert_eq!(SkinLook::named("pactbinder"), Some(SkinLook::Pactbinder));
        assert!(SkinLook::Pactbinder.sixteen() && !SkinLook::Ashen.sixteen());
        for (name, look) in [("minstrel", SkinLook::Minstrel), ("harlequin", SkinLook::Harlequin), ("skald", SkinLook::Skald), ("phantom", SkinLook::Phantom)] {
            assert_eq!(SkinLook::named(name), Some(look));
            assert!(!look.sixteen(), "{name}");
        }
        assert_eq!(SkinLook::named("maestro"), Some(SkinLook::Maestro));
        assert!(SkinLook::Maestro.sixteen());
        for (name, look) in [("breeze", SkinLook::Breeze), ("oni", SkinLook::Oni), ("kitsune", SkinLook::Kitsune), ("viper", SkinLook::Viper)] {
            assert_eq!(SkinLook::named(name), Some(look));
            assert!(!look.sixteen(), "{name}");
        }
        assert_eq!(SkinLook::named("asura"), Some(SkinLook::Asura));
        assert!(SkinLook::Asura.sixteen());
        assert_eq!(SkinLook::named("soulreaver"), Some(SkinLook::Soulreaver));
        assert!(SkinLook::Soulreaver.sixteen() && !SkinLook::Plague.sixteen() && !SkinLook::Moonmoth.sixteen());
        assert_eq!(SkinLook::named("whitestar"), Some(SkinLook::WhiteStar));
        assert!(SkinLook::WhiteStar.sixteen());
        // Emberwake's and Starfall's: 16-pixel skins all
        for name in ["ronin", "slagborn", "pyreheart", "phoenix", "stargazer", "voidstep", "moonlit", "constellation"] {
            assert!(SkinLook::named(name).is_some_and(SkinLook::sixteen), "{name}");
        }
        assert!((0..1400).all(|ms| (0.0..=1.0).contains(&heartbeat(ms as f32))));
        let mut t = Trails::default();
        t.walk(1, 10.0, 10.0, 0);
        t.walk(1, 10.1, 10.0, 50);
        assert!(t.marks(1, 60).is_empty());
        t.walk(1, 10.5, 10.0, 100);
        t.walk(1, 11.0, 10.0, 200);
        assert_eq!(t.marks(1, 210).len(), 2);
        // they fade, and go
        assert!(t.marks(1, 210)[0].2 < 0.2);
        t.walk(1, 11.0, 10.0, 200 + MARK_MS + 10);
        assert!(t.marks(1, 200 + MARK_MS + 20).is_empty());
        // a jump (a teleport) leaves none
        t.walk(1, 40.0, 40.0, 5000);
        assert!(t.marks(1, 5010).is_empty());
    }

    #[test]
    fn cycles_wrap() {
        let (a, c0) = cycle(0, 0, 1000);
        let (b, c1) = cycle(1500, 0, 1000);
        assert!((a - 0.0).abs() < 1e-6 && (b - 0.5).abs() < 1e-6 && c1 == c0 + 1);
    }
}
