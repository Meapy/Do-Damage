// The world drawn through a filter, as the AIR client's Stage3D post effects do: grey while
// paused, nearly black while blind, blurred (swaying) while drunk; washed pale and cold as a
// ghost sees it, lingering at its grave. One triangle covers the screen.
// The look (Options, Graphics) goes on top: a glow round bright light (`fs_bright` picks it out
// at a quarter of the size, `fs_blur` spreads it, twice), and vivid colours with a vignette.
// At low health, blood creeps in from the edges over all of that (`bleed`).
// With HDR on, `fs_hdr` turns the finished frame into scRGB for the display, the glow brighter
// than white.

struct Post {
    // 0 none, 1 grey, 2 blind, 3 blur, 4 a ghost's sight.
    mode: f32,
    // The blur's radius, in pixels; for a ghost's sight, how far it has come over (0 to 1).
    radius: f32,
    texel: vec2<f32>,
    // `fs_blur`'s step, in texels of what it reads.
    dir: vec2<f32>,
    // How strong the glow is, and the vivid colours (0: off).
    glow: f32,
    vivid: f32,
    // HDR: SDR white in scRGB units (0: SDR), and how far past it the glow reaches.
    paper: f32,
    headroom: f32,
    // The world's brightness (1: as drawn).
    bright: f32,
    // Low health (0: none, to 1), its heartbeat (0 to 1), the world's right edge in pixels (the
    // HUD's bar covers the rest), the size of the blood's pixels, and seconds to move it by.
    hurt: f32,
    beat: f32,
    right: f32,
    cell: f32,
    time: f32,
};

@group(0) @binding(0) var scene: texture_2d<f32>;
@group(0) @binding(1) var scene_sampler: sampler;
@group(0) @binding(2) var<uniform> post: Post;
@group(0) @binding(3) var bloom: texture_2d<f32>;
@group(0) @binding(4) var tight: texture_2d<f32>;

// The glow at a pixel: a tight halo that hugs small bright things (shots, sparks), over a wide
// soft one that big ones (lava, fire) cast round them.
// A wide stretch of pale brightness is ground in daylight (sand, shallow water, snow), not a
// light: it mustn't light itself and all that stands on it up to white. There only what is
// brighter than what's round it glows (a shot over sand). Lava is as wide but strongly coloured.
fn glow_at(uv: vec2<f32>) -> vec3<f32> {
    let near = textureSampleLevel(tight, scene_sampler, uv, 0.0).rgb;
    let wide = textureSampleLevel(bloom, scene_sampler, uv, 0.0).rgb;
    let hi = max(wide.r, max(wide.g, wide.b));
    let sat = (hi - min(wide.r, min(wide.g, wide.b))) / max(hi, 0.001);
    let day = smoothstep(0.08, 0.3, hi) * (1.0 - smoothstep(0.75, 0.9, sat));
    let spark = mix(near, max(near - wide, vec3<f32>(0.0)), day);
    return (spark * 0.4 + wide * 0.7 * (1.0 - day)) * post.glow;
}

// The player's brightness. Down, everything dims alike; up, the darks and middles lift while
// white stays white, so nothing bright is blown out.
fn brighten(c: vec3<f32>) -> vec3<f32> {
    if (post.bright > 1.0) {
        return pow(clamp(c, vec3<f32>(0.0), vec3<f32>(1.0)), vec3<f32>(1.0 / post.bright));
    }
    return c * post.bright;
}

struct VertexOut {
    @builtin(position) position: vec4<f32>,
    @location(0) uv: vec2<f32>,
};

@vertex
fn vs_main(@builtin(vertex_index) vi: u32) -> VertexOut {
    let x = f32((vi << 1u) & 2u);
    let y = f32(vi & 2u);
    var out: VertexOut;
    out.position = vec4<f32>(x * 2.0 - 1.0, 1.0 - y * 2.0, 0.0, 1.0);
    out.uv = vec2<f32>(x, y);
    return out;
}

fn filtered(uv: vec2<f32>, px: vec2<f32>) -> vec3<f32> {
    if (post.mode > 2.5 && post.mode < 3.5) {
        // A 7 × 7 spread of samples over the radius.
        var sum = vec4<f32>(0.0);
        for (var i = -3; i <= 3; i++) {
            for (var j = -3; j <= 3; j++) {
                let d = vec2<f32>(f32(i), f32(j)) / 3.0 * post.radius * post.texel;
                sum += textureSampleLevel(scene, scene_sampler, uv + d, 0.0);
            }
        }
        return (sum / 49.0).rgb;
    }
    // The pixel itself, read exactly: filtering could soften the art.
    let c = textureLoad(scene, vec2<i32>(px), 0).rgb;
    if (post.mode > 3.5) {
        // A ghost's sight: the colour drained to a moonlit blue, the lights keeping a little of
        // theirs, the darks lifted a touch toward a deep violet, so the world reads as beyond.
        let l = dot(c, vec3<f32>(0.3, 0.59, 0.11));
        let moon = vec3<f32>(l) * vec3<f32>(0.80, 0.90, 1.12) + vec3<f32>(0.035, 0.03, 0.085) * (1.0 - l);
        let keep = 0.18 * smoothstep(0.55, 0.95, max(c.r, max(c.g, c.b)));
        return mix(c, moon, clamp(post.radius, 0.0, 1.0) * (1.0 - keep));
    }
    if (post.mode > 1.5) {
        // Map.BLIND_FILTER: each channel 0.05 × (r + g + b).
        return vec3<f32>(0.05 * (c.r + c.g + c.b));
    }
    if (post.mode > 0.5) {
        // MoreColorUtil.greyscaleFilterMatrix.
        return vec3<f32>(dot(c, vec3<f32>(0.3, 0.59, 0.11)));
    }
    return c;
}

fn hash(p: vec2<f32>) -> f32 {
    var q = fract(vec3<f32>(p.x, p.y, p.x) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return fract((q.x + q.y) * q.z);
}

// Smooth noise, 0 to 1, a bump a unit.
fn noise(p: vec2<f32>) -> f32 {
    let i = floor(p);
    let f = fract(p);
    let u = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2<f32>(1.0, 0.0)), u.x),
        mix(hash(i + vec2<f32>(0.0, 1.0)), hash(i + vec2<f32>(1.0, 1.0)), u.x), u.y);
}

// A 2 × 2 ordered dither's threshold, and the 4 × 4 one made of two.
fn dither2(p: vec2<f32>) -> f32 {
    let a = floor(p);
    return fract(a.x * 0.5 + a.y * a.y * 0.75);
}

fn dither4(p: vec2<f32>) -> f32 {
    return dither2(p * 0.5) * 0.25 + dither2(p) + 0.03125;
}

// Low health: blood creeping in from the sides, pooled in the corners, in pixels the size of the
// art's and five shades barely dithered into each other, its edge licking slowly inward and
// swelling with the heart. The world shows through it, and what's bright and coloured (shots)
// most of all, so nothing hides in it.
fn bleed(c: vec3<f32>, px: vec2<f32>) -> vec3<f32> {
    let at = floor(px / post.cell);
    let p = (at + 0.5) * post.cell;
    let size = vec2<f32>(post.right, 1.0 / post.texel.y);
    let edge = max(min(p, size - p), vec2<f32>(0.0)) / min(size.x, size.y);
    let t = post.time;
    let n = 0.6 * noise(at * 0.13 + vec2<f32>(t * 0.25, t * -0.4)) + 0.4 * noise(at * 0.37 + vec2<f32>(t * -0.5, t * 0.6));
    let reach = (0.07 + 0.075 * post.hurt) * (1.0 + 0.2 * post.beat);
    let near = clamp(1.0 - edge / reach, vec2<f32>(0.0), vec2<f32>(1.0));
    let corner = clamp(1.0 - edge / (reach * 2.4), vec2<f32>(0.0), vec2<f32>(1.0));
    let deep = (1.0 - (1.0 - near.x) * (1.0 - near.y) + 0.55 * sqrt(corner.x * corner.y)) * (0.45 + n);
    let shade = clamp(floor(deep * 5.0 + 0.35 + 0.3 * dither4(at)) / 5.0, 0.0, 1.0);
    let hi = max(c.r, max(c.g, c.b));
    let sat = (hi - min(c.r, min(c.g, c.b))) / max(hi, 0.001);
    let keep = 0.6 * smoothstep(0.6, 0.9, hi) * smoothstep(0.35, 0.6, sat);
    let much = shade * (0.6 + 0.2 * post.hurt + 0.08 * post.beat) * (1.0 - keep);
    let light = dot(c, vec3<f32>(0.299, 0.587, 0.114));
    // darker the deeper it is
    let blood = (vec3<f32>(0.40 + 0.14 * post.beat, 0.0, 0.03) + vec3<f32>(0.5, 0.1, 0.12) * light) * (1.0 - 0.45 * shade);
    return mix(c, blood, much);
}

@fragment
fn fs_main(in: VertexOut) -> @location(0) vec4<f32> {
    var c = filtered(in.uv, in.position.xy);
    if (post.glow > 0.0) {
        // Screen blend: bright light spills onto what's round it without going past white.
        let b = glow_at(in.uv);
        c = 1.0 - (1.0 - c) * (1.0 - min(b, vec3<f32>(1.0)));
    }
    if (post.vivid > 0.0) {
        // Vibrance: muted colours gain a little saturation; greys and strong colours hardly any.
        let l = dot(c, vec3<f32>(0.299, 0.587, 0.114));
        let sat = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
        c = mix(vec3<f32>(l), c, 1.0 + 1.2 * post.vivid * sat * (1.0 - sat));
        // A light S curve for contrast.
        c = clamp(c, vec3<f32>(0.0), vec3<f32>(1.0));
        c = mix(c, c * c * (3.0 - 2.0 * c), 0.12 * post.vivid);
        // The far corners a touch darker.
        let d = (in.uv - 0.5) * vec2<f32>(1.0, post.texel.x / post.texel.y);
        c *= 1.0 - 0.18 * post.vivid * smoothstep(0.45, 0.85, length(d) * 1.2);
    }
    // Not while blind: turning it up would show what blindness hides.
    if (post.mode < 1.5 || post.mode > 2.5 || post.bright < 1.0) {
        c = brighten(c);
    }
    if (post.hurt > 0.0) {
        c = bleed(c, in.position.xy);
    }
    // With HDR the world leaves alpha 0, so `fs_hdr` knows where the interface covers it.
    return vec4<f32>(c, select(1.0, 0.0, post.paper > 0.0));
}

// What glows: light, bright in every channel it has, such as lava, fire, magic and shots. Its
// brightness is half its strongest channel and half its luminance, so a strong red or blue wall
// (one channel) stays as it is, and so does white sand or stone (no colour). Averaged over a
// 4 × 4 block with four filtered samples.
fn bright(uv: vec2<f32>) -> vec3<f32> {
    let c = textureSampleLevel(scene, scene_sampler, uv, 0.0).rgb;
    let hi = max(c.r, max(c.g, c.b));
    let key = 0.5 * hi + 0.5 * dot(c, vec3<f32>(0.299, 0.587, 0.114));
    let sat = (hi - min(c.r, min(c.g, c.b))) / max(hi, 0.001);
    return c * smoothstep(0.7, 0.92, key) * (0.3 + 0.7 * sat);
}

@fragment
fn fs_bright(in: VertexOut) -> @location(0) vec4<f32> {
    let t = post.texel;
    let a = bright(in.uv + vec2<f32>(-t.x, -t.y));
    let b = bright(in.uv + vec2<f32>(t.x, -t.y));
    let c = bright(in.uv + vec2<f32>(-t.x, t.y));
    let d = bright(in.uv + vec2<f32>(t.x, t.y));
    // Half the average, half the brightest: a spark a pixel or two wide keeps its light, where
    // averaging alone would thin it sixteen times; a wide area (lava) is the same either way.
    return vec4<f32>((a + b + c + d) / 8.0 + max(max(a, b), max(c, d)) * 0.5, 1.0);
}

fn tap(uv: vec2<f32>) -> vec3<f32> {
    return textureSampleLevel(scene, scene_sampler, uv, 0.0).rgb;
}

// Five filtered samples along the step, each pair two texels apart: a wide Gaussian. (Written
// out: loops over a constant array crashed AMD's Vulkan driver.)
@fragment
fn fs_blur(in: VertexOut) -> @location(0) vec4<f32> {
    let d1 = post.dir * 2.7692;
    let d2 = post.dir * 6.4616;
    let sum = tap(in.uv) * 0.2270 + (tap(in.uv + d1) + tap(in.uv - d1)) * 0.3162
        + (tap(in.uv + d2) + tap(in.uv - d2)) * 0.0703;
    return vec4<f32>(sum, 1.0);
}

fn to_linear(c: vec3<f32>) -> vec3<f32> {
    return select(pow((c + 0.055) / 1.055, vec3<f32>(2.4)), c / 12.92, c <= vec3<f32>(0.04045));
}

// The finished frame (world and interface, as SDR draws them) into scRGB at Windows' SDR white,
// and where the world shows, the glow again as light brighter than white.
@fragment
fn fs_hdr(in: VertexOut) -> @location(0) vec4<f32> {
    let f = textureLoad(scene, vec2<i32>(in.position.xy), 0);
    var c = to_linear(f.rgb) * post.paper;
    if (post.glow > 0.0) {
        let b = glow_at(in.uv);
        c += to_linear(min(b, vec3<f32>(1.0)) * min(post.bright, 1.0)) * post.paper * post.headroom * (1.0 - f.a);
    }
    return vec4<f32>(c, 1.0);
}
