//! The game data: ground tiles and objects from the XML files the manifest lists, read the way
//! the AIR client reads them. Later files replace earlier entries of the same type, as there.

pub mod animation;
pub mod imprint;
pub mod ground;
pub mod model;
pub mod object;
pub mod realm;
pub mod shiny;
pub mod texture;
pub mod wisdom;
pub mod xml;

pub use animation::{shot_frame, AnimationData, Animations};
pub use ground::{Animate, AnimateKind, Ground};
pub use model::{Model, ModelFace};
pub use object::{EffectProps, ModelLook, ObjectClass, ObjectDesc, ParticleDesc, ProjectileDesc, ShotLook, Trail};
pub use texture::{TextureData, TextureRef};

use bsk_assets::{AssetSource, Manifest};
use std::collections::HashMap;

#[derive(Default)]
pub struct GameData {
    pub grounds: rustc_hash::FxHashMap<u16, Ground>,
    pub objects: rustc_hash::FxHashMap<u16, ObjectDesc>,
    pub object_ids: rustc_hash::FxHashMap<String, u16>,
    pub ground_ids: HashMap<String, u16>,
    /// 3D models by name (`<Model>` in object XML).
    pub models: rustc_hash::FxHashMap<String, Model>,
    /// Particles by id (particles.xml), for objects' `XMLEffect`s.
    pub particles: HashMap<String, ParticleDesc>,
    /// The classes players can pick (`<Player/>` objects, not `<AdminOnly/>`), by type: the item
    /// tooltips list which of them use an item.
    pub classes: Vec<u16>,
}

impl GameData {
    /// Give every object the name `name` makes of its English one.
    pub fn rename(&mut self, name: impl Fn(&str) -> &str) {
        for d in self.objects.values_mut() {
            d.display_id = name(&d.english).to_owned();
        }
    }

    /// Read every ground and object file of the manifest.
    pub async fn load(source: &AssetSource, manifest: &Manifest) -> Result<Self, String> {
        // All at once: in a browser each is a download.
        let (grounds, objects) = futures::join!(
            futures::future::join_all(manifest.ground_xml.iter().map(|f| source.load(f))),
            futures::future::join_all(manifest.object_xml.iter().map(|f| source.load(f)))
        );
        let mut data = GameData::default();
        for (file, bytes) in manifest.ground_xml.iter().zip(grounds) {
            data.add_grounds(&text(file, bytes)?).map_err(|e| format!("{file}: {e}"))?;
        }
        for (file, bytes) in manifest.object_xml.iter().zip(objects) {
            data.add_objects(&text(file, bytes)?).map_err(|e| format!("{file}: {e}"))?;
        }
        // particles.xml: what objects' XMLEffects give off.
        if !manifest.particles.is_empty() {
            let bytes = source.load(&manifest.particles).await;
            match text(&manifest.particles, bytes).and_then(|t| elements(&t, "Particle")) {
                Ok(nodes) => {
                    for p in nodes {
                        data.particles.insert(p.attr("id").unwrap_or("").to_owned(), ParticleDesc::from_xml(&p));
                    }
                }
                Err(e) => log::warn!("{}: {e}", manifest.particles),
            }
        }
        let models = futures::future::join_all(manifest.models.iter().map(|m| source.load(&m.file))).await;
        for (def, bytes) in manifest.models.iter().zip(models) {
            match Model::parse(&text(&def.file, bytes)?) {
                Ok(m) => {
                    data.models.insert(def.name.clone(), m);
                }
                // Model3D.parseFromOBJ skips a broken model with a trace; so do we.
                Err(e) => log::warn!("{}: {e}", def.file),
            }
        }
        Ok(data)
    }

    pub fn add_grounds(&mut self, xml: &str) -> Result<(), String> {
        for node in elements(xml, "Ground")? {
            let g = Ground::from_xml(&node);
            self.ground_ids.insert(g.id.clone(), g.tile_type);
            self.grounds.insert(g.tile_type, g);
        }
        Ok(())
    }

    pub fn add_objects(&mut self, xml: &str) -> Result<(), String> {
        for node in elements(xml, "Object")? {
            // Pets are kept apart in the AIR client (petXMLDataLibrary_), not as objects.
            if node.has("PetBehavior") || node.has("PetAbility") {
                continue;
            }
            let o = ObjectDesc::from_xml(&node);
            self.classes.retain(|&t| t != o.object_type);
            if o.player && !node.has("AdminOnly") {
                let at = self.classes.partition_point(|&t| t < o.object_type);
                self.classes.insert(at, o.object_type);
            }
            self.object_ids.insert(o.id.clone(), o.object_type);
            self.objects.insert(o.object_type, o);
        }
        Ok(())
    }
}

fn text(file: &str, bytes: bsk_assets::Result<Vec<u8>>) -> Result<String, String> {
    let bytes = bytes.map_err(|e| e.to_string())?;
    // Some files start with a UTF-8 byte order mark, and a few hold stray non-UTF-8 bytes that
    // Flash reads past; replace those rather than reject the file.
    let bytes = bytes.strip_prefix(b"\xEF\xBB\xBF").unwrap_or(&bytes);
    if std::str::from_utf8(bytes).is_err() {
        log::warn!("{file}: not valid UTF-8; bad bytes replaced");
    }
    Ok(String::from_utf8_lossy(bytes).into_owned())
}

/// The top-level children named `name` of an XML document.
fn elements(xml: &str, name: &str) -> Result<Vec<xml::Element>, String> {
    let doc = roxmltree::Document::parse_with_options(
        xml,
        roxmltree::ParsingOptions { allow_dtd: true, ..Default::default() },
    )
    .map_err(|e| e.to_string())?;
    Ok(doc.root_element().children().filter(|n| n.has_tag_name(name)).map(xml::Element::from_node).collect())
}

#[cfg(test)]
mod tests {
    use super::*;

    /// Reads the real data files from the repository.
    #[test]
    fn real_data_loads() {
        let source = AssetSource::locate().expect("run inside the repository");
        let manifest = pollster::block_on(source.manifest()).unwrap();
        let data = pollster::block_on(GameData::load(&source, &manifest)).unwrap();
        assert!(data.grounds.len() > 300, "{} grounds", data.grounds.len());
        assert!(data.objects.len() > 3000, "{} objects", data.objects.len());

        // Spot checks against Ground.xml and Players.xml.
        let water = &data.grounds[&0x17];
        assert_eq!(water.id, "Black Water Light");
        assert_eq!(water.animate.kind, AnimateKind::Wave);
        assert!(water.sink && (water.speed - 0.7).abs() < 1e-9 && water.blend_priority == 2);
        // a ground that hurts shows what hurts: the Lair of Draconis's miasma is all in its <Top>
        for g in data.grounds.values().filter(|g| g.top.is_some()) {
            let miasma = g.id.starts_with("LOD Miasma");
            assert!(g.top_on_ground || !(miasma || g.max_damage > 0), "{} hides its top", g.id);
        }
        assert!(data.grounds.values().filter(|g| g.id.starts_with("LOD Miasma") && g.top_on_ground).count() > 60);

        let wizard = &data.objects[&data.object_ids["Wizard"]];
        assert_eq!(wizard.class, ObjectClass::Player);
        assert!(matches!(&wizard.texture.main, TextureRef::Animated { set, .. } if set == "players"));
        assert!(data.models.len() > 40, "{} models", data.models.len());
        assert!(!data.models["Four High Wall"].faces.is_empty());

        // a Monk's fists fire their tier's chi strike (tools/draw_monk.py)
        let fists = &data.objects[&data.object_ids["Serpent Fang Gauntlets"]];
        let shot = &fists.projectiles[&0].object_id;
        assert_eq!(shot, "Monk Chi Strike 7");
        let strike = &data.objects[&data.object_ids[shot.as_str()]];
        assert!(matches!(&strike.texture.main, TextureRef::Image { set, index } if set == "monkStrikes8x8" && *index == 7), "{:?}", strike.texture.main);
    }

    /// Every monster's and player's picture is on its sheet. One past the end draws nothing: a
    /// sheet registered in tools/gen_rs_manifest.py with the whole sheet's size, not one
    /// character's block, holds one character, and the rest are invisible.
    #[test]
    fn animated_pictures_are_on_their_sheets() {
        let source = AssetSource::locate().expect("run inside the repository");
        let manifest = pollster::block_on(source.manifest()).unwrap();
        let data = pollster::block_on(GameData::load(&source, &manifest)).unwrap();
        let mut counts = std::collections::HashMap::new();
        for c in &manifest.animated_chars {
            let bytes = pollster::block_on(source.load(&c.file)).unwrap();
            let image = bsk_assets::decode_image(&c.file, &bytes).unwrap();
            counts.insert(c.name.as_str(), (image.width() / c.sheet_w).max(1) * (image.height() / c.sheet_h));
        }
        let mut missing = Vec::new();
        for o in data.objects.values() {
            for tex in std::iter::once(&o.texture).chain(o.texture.alt.values()) {
                if let TextureRef::Animated { set, index } = &tex.main {
                    if counts.get(set.as_str()).is_some_and(|n| index >= n) {
                        missing.push(format!("{}: {set} {index}", o.id));
                    }
                }
            }
        }
        assert!(missing.is_empty(), "{missing:?}");
    }

    /// A finer picture stands no taller (`<Detail>`), and everything the Elder dungeons' monsters fire
    /// is an object of its own with a size of its own (tools/elder).
    #[test]
    fn elder_bosses_and_their_shots() {
        let source = AssetSource::locate().expect("run inside the repository");
        let manifest = pollster::block_on(source.manifest()).unwrap();
        let data = pollster::block_on(GameData::load(&source, &manifest)).unwrap();
        let by_id = |id: &str| data.objects.values().find(|o| o.id == id);
        let queen = by_id("Elder Stheno the Snake Queen").unwrap();
        assert!(queen.detail > 1.0, "{}", queen.detail);
        assert_eq!(by_id("Snake").map_or(1.0, |o| o.detail), 1.0);
        let shots: std::collections::HashSet<&str> = data.objects.values().map(|o| o.id.as_str()).collect();
        let mut wrong = Vec::new();
        for o in data.objects.values() {
            for p in o.xml.children_named("Projectile") {
                let shot = p.text_of("ObjectId").unwrap_or_default();
                if (shot.starts_with("Elder Shot: ") || shot.starts_with("Raised Shot: ")) && (!shots.contains(shot) || !p.has("Size")) {
                    wrong.push(format!("{}: {shot}", o.id));
                }
            }
        }
        assert!(wrong.is_empty(), "{wrong:?}");
        // every picture they name is in a sheet the client loads
        fn files(e: &xml::Element, out: &mut Vec<String>) {
            if e.name == "Texture" || e.name == "AnimatedTexture" {
                out.extend(e.text_of("File").map(str::to_string));
            }
            e.children.iter().for_each(|c| files(c, out));
        }
        let sheets: std::collections::HashSet<&str> =
            manifest.image_sets.iter().map(|s| s.name.as_str()).chain(manifest.animated_chars.iter().map(|c| c.name.as_str())).collect();
        for o in data.objects.values() {
            let mut named = Vec::new();
            files(&o.xml, &mut named);
            named.retain(|f| (f.starts_with("elder") || f.starts_with("raised")) && !sheets.contains(f.as_str()));
            wrong.extend(named.iter().map(|f| format!("{}: {f}", o.id)));
        }
        assert!(wrong.is_empty(), "{wrong:?}");
    }
}
