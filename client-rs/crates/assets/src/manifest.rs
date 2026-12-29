use serde::Deserialize;

/// `assets/manifest.json`: everything the client loads.
#[derive(Debug, Clone, Deserialize)]
pub struct Manifest {
    /// A sheet cut into `w`×`h` tiles, numbered left to right, top to
    /// bottom. A later set with the same name replaces an earlier one.
    pub image_sets: Vec<ImageSetDef>,
    /// Character sheets, one `sheet_w`×`sheet_h` block per character.
    pub animated_chars: Vec<AnimatedCharDef>,
    pub models: Vec<ModelDef>,
    pub particles: String,
    pub ground_xml: Vec<String>,
    pub object_xml: Vec<String>,
    pub region_xml: Vec<String>,
    pub fonts: Fonts,
    /// The game's text in each language but English (code -> file).
    #[serde(default)]
    pub texts: std::collections::HashMap<String, String>,
    /// Images for the screens outside the game.
    #[serde(default)]
    pub screens: Screens,
    /// A hash of each file's contents (path -> hash), which the web build adds
    /// (build_client_rs.py --web) so browsers ask for each file by its own version and keep it
    /// across builds until it changes.
    #[serde(default)]
    pub versions: std::collections::HashMap<String, String>,
    /// Words drawn as pictures in chat and speech balloons.
    #[serde(default)]
    pub emotes: Vec<EmoteDef>,
}

#[derive(Debug, Clone, Deserialize)]
pub struct EmoteDef {
    /// The text that turns into it, like `:)` or `:kappa:`.
    pub code: String,
    /// (image set, index) of each frame; more than one is animated.
    pub frames: Vec<(String, u32)>,
    #[serde(default = "one")]
    pub scale: f32,
}

fn one() -> f32 {
    1.0
}

#[derive(Debug, Clone, Default, Deserialize)]
pub struct Screens {
    /// The title screen's background.
    #[serde(default)]
    pub title: Option<String>,
}

#[derive(Debug, Clone, Deserialize)]
pub struct ImageSetDef {
    pub name: String,
    /// `None` for a set of fully transparent tiles ("invisible").
    pub file: Option<String>,
    pub w: u32,
    pub h: u32,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize)]
#[serde(rename_all = "lowercase")]
pub enum Facing {
    Right,
    Down,
}

#[derive(Debug, Clone, Deserialize)]
pub struct AnimatedCharDef {
    pub name: String,
    pub file: String,
    pub mask: Option<String>,
    pub w: u32,
    pub h: u32,
    pub sheet_w: u32,
    pub sheet_h: u32,
    pub dir: Facing,
}

#[derive(Debug, Clone, Deserialize)]
pub struct ModelDef {
    pub name: String,
    pub file: String,
}

#[derive(Debug, Clone, Deserialize)]
pub struct Fonts {
    pub regular: String,
    pub bold: String,
    /// The fonts for letters those two lack, each loaded when it's needed.
    #[serde(default)]
    pub others: Vec<OtherFont>,
}

#[derive(Debug, Clone, Deserialize)]
pub struct OtherFont {
    /// What the client calls it: `kr`, `jp`, `sc`, `tc`, `latin`, `names`.
    pub name: String,
    pub regular: String,
    /// `None`: the client thickens the regular one's letters.
    #[serde(default)]
    pub bold: Option<String>,
}

impl Manifest {
    pub fn parse(bytes: &[u8]) -> crate::Result<Self> {
        serde_json::from_slice(bytes)
            .map_err(|source| crate::Error::Json { path: "manifest.json".into(), source })
    }

    /// Every sprite sheet file (images and masks), each once, in first-use order.
    pub fn sheet_files(&self) -> Vec<&str> {
        let mut seen = std::collections::HashSet::new();
        let sets = self.image_sets.iter().filter_map(|s| s.file.as_deref());
        let chars = self
            .animated_chars
            .iter()
            .flat_map(|c| std::iter::once(c.file.as_str()).chain(c.mask.as_deref()));
        sets.chain(chars).filter(|f| seen.insert(*f)).collect()
    }
}

#[cfg(test)]
mod tests {
    use super::Manifest;
    use std::collections::BTreeSet;
    use std::path::{Path, PathBuf};

    /// What only the servers (the worlds) and the wiki (the sets) read.
    const OTHERS: [&str; 4] =
        ["xml/Dungeons.xml", "xml/Worlds.xml", "xml/custom/DoomedRealmsWorlds.xml", "xml/prod/EquipmentSets.xml"];

    fn files(dir: &Path, root: &Path, out: &mut BTreeSet<String>) {
        for entry in std::fs::read_dir(dir).unwrap() {
            let path: PathBuf = entry.unwrap().path();
            if path.is_dir() {
                files(&path, root, out);
            } else {
                out.insert(path.strip_prefix(root).unwrap().to_string_lossy().replace('\\', "/"));
            }
        }
    }

    /// The manifest is written by hand: every file it names is there (in that very case, which
    /// Windows wouldn't mind but the Linux servers do), and every file in `assets/` is named.
    #[test]
    fn lists_every_asset() {
        let root = Path::new(concat!(env!("CARGO_MANIFEST_DIR"), "/../../../assets"));
        let m = Manifest::parse(&std::fs::read(root.join("manifest.json")).unwrap()).unwrap();
        let mut named: BTreeSet<String> = m.sheet_files().into_iter().map(String::from).collect();
        named.extend(m.models.iter().map(|x| x.file.clone()));
        named.extend(m.ground_xml.iter().chain(&m.object_xml).chain(&m.region_xml).cloned());
        named.extend([m.particles.clone(), m.fonts.regular.clone(), m.fonts.bold.clone()]);
        for font in &m.fonts.others {
            named.insert(font.regular.clone());
            named.extend(font.bold.clone());
        }
        named.extend(m.texts.values().cloned());
        named.extend(m.screens.title.clone());

        let mut there = BTreeSet::new();
        files(root, root, &mut there);
        there.retain(|f| f != "manifest.json" && !f.ends_with("OFL.txt") && !f.ends_with("desktop.ini"));
        let missing: Vec<_> = named.difference(&there).collect();
        assert!(missing.is_empty(), "the manifest names files that aren't there: {missing:?}");
        let unnamed: Vec<_> = there.difference(&named).filter(|f| !OTHERS.contains(&f.as_str())).collect();
        assert!(unnamed.is_empty(), "list these in assets/manifest.json: {unnamed:?}");
    }
}
