//! Ground tiles (`GroundProperties.as`, `GroundLibrary.as`).

use crate::object::display_name;
use crate::texture::{TextureData, TextureRef};
use crate::xml::Element;

#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub enum AnimateKind {
    #[default]
    None,
    Wave,
    Flow,
}

#[derive(Debug, Clone, Copy, PartialEq, Default)]
pub struct Animate {
    pub kind: AnimateKind,
    pub dx: f64,
    pub dy: f64,
}

impl Animate {
    fn from_xml(xml: &Element) -> Self {
        let kind = match xml.text.as_str() {
            "Wave" => AnimateKind::Wave,
            "Flow" => AnimateKind::Flow,
            _ => AnimateKind::None,
        };
        Animate { kind, dx: xml.attr_number("dx", 0.0), dy: xml.attr_number("dy", 0.0) }
    }
}

#[derive(Debug, Clone)]
pub struct Ground {
    pub tile_type: u16,
    pub id: String,
    pub display_id: String,
    pub texture: TextureData,
    pub no_walk: bool,
    pub min_damage: i32,
    pub max_damage: i32,
    pub animate: Animate,
    pub blend_priority: i32,
    pub composite_priority: i32,
    pub speed: f64,
    pub x_offset: f64,
    pub y_offset: f64,
    pub slide_amount: f64,
    pub push: bool,
    pub sink: bool,
    pub sinking: bool,
    /// `<Lift>`: how high, in tiles, this ground lifts what stands on it (the Nexus garden's
    /// arched bridges: the deck is drawn by a model, the players walk up and over it).
    pub lift: f64,
    pub random_offset: bool,
    pub edge: Option<TextureData>,
    pub corner: Option<TextureData>,
    pub inner_corner: Option<TextureData>,
    pub same_type_edge_mode: bool,
    pub top: Option<(TextureData, Animate)>,
    /// `<Top>` lies on the ground, over the tile (the Lair of Draconis's miasma): always where the
    /// ground hurts, so no hazard goes unseen, and where the XML has `<TopOnGround/>` (its edges).
    pub top_on_ground: bool,
    /// `<Mosaic w="4" h="4"/>`: its pictures are one, cut into tiles row by row, laid over the
    /// ground by position (the upper Crucible's floors), not picked at random.
    pub mosaic: Option<(i32, i32)>,
    /// The same of its `<Top>` (`<Top>…<Mosaic w="4" h="4"/></Top>`).
    pub top_mosaic: Option<(i32, i32)>,
    /// `<Lit/>`: it gives its own light: the dark that falls on a floor (the Stormspire's Blackout)
    /// leaves it bright.
    pub lit: bool,
    /// `<Light>r,g,b</Light>`: a lamp shines on it, its picture this many times as bright in each
    /// colour (the Elder dungeons' floors round a brazier, each the plain floor's own picture).
    pub light: Option<[f32; 3]>,
    /// `<Color>`: the minimap colour, if given (otherwise the texture's most common colour).
    pub color: Option<u32>,
    pub xml: Element,
}

fn mosaic(xml: &Element) -> Option<(i32, i32)> {
    xml.child("Mosaic").map(|m| (m.attr_int("w", 1).max(1), m.attr_int("h", 1).max(1)))
}

/// A ground's pictures, or its Top's. A `<Mosaic … run="true"/>` names only the first: the rest
/// follow it in its sheet.
fn texture(xml: &Element) -> TextureData {
    let first = TextureData::from_xml(xml);
    let run = xml.child("Mosaic").is_some_and(|m| m.attr("run") == Some("true"));
    match (&first.main, mosaic(xml)) {
        (TextureRef::Image { set, index }, Some((w, h))) if run => {
            let nth = |i: u32| TextureData { main: TextureRef::Image { set: set.clone(), index: index + i }, ..first.clone() };
            let all = (0..(w * h).min(256) as u32).map(nth).collect();
            TextureData { main: TextureRef::Random(all), ..first }
        }
        _ => first,
    }
}

impl Ground {
    pub fn from_xml(xml: &Element) -> Self {
        let tex = |name: &str| xml.child(name).map(TextureData::from_xml);
        let edge = tex("Edge");
        Ground {
            tile_type: xml.attr_int("type", 0) as u16,
            id: xml.attr("id").unwrap_or("").to_owned(),
            display_id: display_name(xml.text_of("DisplayId"), xml.attr("id")),
            texture: texture(xml),
            no_walk: xml.has("NoWalk"),
            min_damage: xml.int("MinDamage", 0),
            max_damage: xml.int("MaxDamage", 0),
            animate: xml.child("Animate").map(Animate::from_xml).unwrap_or_default(),
            blend_priority: xml.int("BlendPriority", -1),
            composite_priority: xml.int("CompositePriority", 0),
            speed: xml.number("Speed", 1.0),
            x_offset: xml.number("XOffset", 0.0),
            y_offset: xml.number("YOffset", 0.0),
            slide_amount: xml.number("SlideAmount", 0.0),
            push: xml.has("Push"),
            sink: xml.has("Sink"),
            sinking: xml.has("Sinking"),
            lift: xml.number("Lift", 0.0),
            random_offset: xml.has("RandomOffset"),
            corner: edge.as_ref().and_then(|_| tex("Corner")),
            inner_corner: edge.as_ref().and_then(|_| tex("InnerCorner")),
            edge,
            same_type_edge_mode: xml.has("SameTypeEdgeMode"),
            top: xml.child("Top").map(|t| {
                (texture(t), xml.child("TopAnimate").map(Animate::from_xml).unwrap_or_default())
            }),
            top_on_ground: xml.has("Top") && !xml.has("Roof") && (xml.has("TopOnGround") || xml.int("MaxDamage", 0) > 0),
            mosaic: mosaic(xml),
            top_mosaic: xml.child("Top").and_then(mosaic),
            lit: xml.has("Lit"),
            light: xml.text_of("Light").and_then(|t| {
                let mut v = t.split(',').map(|n| n.trim().parse::<f32>().ok().filter(|n| (0.0..=4.0).contains(n)));
                Some([v.next()??, v.next()??, v.next()??])
            }),
            color: xml.child("Color").map(|c| crate::xml::as3_int(&c.text) as u32),
            xml: xml.clone(),
        }
    }

    /// Which of its pictures the square (x, y) shows (`TextureData::pick`).
    pub fn picture(&self, x: i32, y: i32) -> i32 {
        match self.mosaic {
            Some((w, h)) => x.rem_euclid(w) + y.rem_euclid(h) * w,
            None => tile_hash(x, y),
        }
    }
}

const LOOKUP: [i64; 7] = [26171, 44789, 20333, 70429, 98257, 59393, 33961];

/// `Square.hash`: which random texture a tile at (x, y) shows. AS3 multiplies as a double, so
/// the product doesn't wrap.
pub fn tile_hash(x: i32, y: i32) -> i32 {
    let l = LOOKUP[((x + y).rem_euclid(7)) as usize];
    let val = ((x << 16) | y) ^ 81397550;
    ((val as i64 * l) % 65535) as i32
}

#[cfg(test)]
mod tests {
    #[test]
    fn a_mosaic_is_laid_by_position() {
        let doc = roxmltree::Document::parse(r#"<Ground type="0x1" id="a"><Mosaic w="4" h="2"/></Ground>"#).unwrap();
        let g = super::Ground::from_xml(&crate::xml::Element::from_node(doc.root_element()));
        assert_eq!([g.picture(0, 0), g.picture(3, 0), g.picture(4, 1), g.picture(5, 3)], [0, 3, 4, 5]);
        assert_eq!(g.top_mosaic, None);
        let doc = roxmltree::Document::parse(r#"<Ground type="0x1" id="a"><Top><Mosaic w="4" h="2"/></Top></Ground>"#).unwrap();
        let g = super::Ground::from_xml(&crate::xml::Element::from_node(doc.root_element()));
        assert_eq!((g.mosaic, g.top_mosaic), (None, Some((4, 2))));
    }

    #[test]
    fn a_mosaic_may_name_its_first_picture_only() {
        let doc = roxmltree::Document::parse(
            r#"<Ground type="0x1" id="a"><Texture><File>f</File><Index>0x10</Index></Texture><Mosaic w="3" h="2" run="true"/></Ground>"#,
        )
        .unwrap();
        let g = super::Ground::from_xml(&crate::xml::Element::from_node(doc.root_element()));
        let index = |i: i32| match &g.texture.pick(i).main {
            crate::texture::TextureRef::Image { index, .. } => *index,
            _ => u32::MAX,
        };
        assert_eq!([index(0), index(2), index(5)], [16, 18, 21]);
    }

    #[test]
    fn a_floor_may_be_lit_by_a_lamp() {
        let light = |s: &str| {
            let doc = roxmltree::Document::parse(s).unwrap();
            super::Ground::from_xml(&crate::xml::Element::from_node(doc.root_element())).light
        };
        assert_eq!(light(r#"<Ground type="0x1" id="a"><Light>1.2, 1.1,0.9</Light></Ground>"#), Some([1.2, 1.1, 0.9]));
        assert_eq!(light(r#"<Ground type="0x1" id="a"><Light>bright</Light></Ground>"#), None);
        assert_eq!(light(r#"<Ground type="0x1" id="a"/>"#), None);
    }

    #[test]
    fn tile_hash_matches_as3() {
        // (0,0): (0 ^ 81397550) * 26171 % 65535, computed in doubles.
        assert_eq!(super::tile_hash(0, 0), ((81397550i64 * 26171) % 65535) as i32);
        // (1,2): LOOKUP[3]; (3,4): 3 + 4 wraps to LOOKUP[0].
        assert_eq!(super::tile_hash(1, 2), ((((1 << 16) | 2) ^ 81397550) as i64 * 70429 % 65535) as i32);
        assert_eq!(super::tile_hash(3, 4), ((((3 << 16) | 4) ^ 81397550) as i64 * 26171 % 65535) as i32);
    }
}
