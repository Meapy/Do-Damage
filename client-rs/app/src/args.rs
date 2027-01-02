//! The command line, read once (none in the browser). A flag has to be in `ALONE` or `VALUED`:
//! the client refuses any other (`login::startup`), so a typo doesn't pass for a working run.

use std::sync::OnceLock;

/// The flags that stand alone.
pub const ALONE: &[&str] = &["--stay", "--bench", "--resume", "--no-update", "--touch"];

/// The flags that take a value: the next argument.
pub const VALUED: &[&str] = &[
    "--account",
    "--credentials",
    "--lang",
    // screenshots
    "--shot",
    "--shot-after",
    "--size",
    "--display-of",
    "--look",
    "--brightness",
    "--safe",
    // scripted input
    "--hold",
    "--cast",
    "--walk-to",
    "--aim",
    "--say",
    "--type",
    "--mouse",
    "--mouse-script",
    "--fingers",
    // what to open
    "--screen",
    "--options",
    "--replay",
    "--npc",
    "--chat",
    "--quests",
    "--pass",
    "--track",
    "--champions",
    "--effect",
];

/// The arguments after the program's name.
pub fn all() -> &'static [String] {
    static ARGS: OnceLock<Vec<String>> = OnceLock::new();
    ARGS.get_or_init(|| std::env::args().skip(1).collect())
}

/// Whether a flag was given.
pub fn flag(name: &str) -> bool {
    all().iter().any(|a| a == name)
}

/// A flag's value.
pub fn value(name: &str) -> Option<&'static str> {
    values(name).next()
}

/// The values of a flag that may be given more than once.
pub fn values(name: &str) -> impl Iterator<Item = &'static str> + '_ {
    all().windows(2).filter(move |w| w[0] == name).map(|w| w[1].as_str())
}

/// The first argument the client doesn't know, if any.
#[cfg_attr(target_arch = "wasm32", allow(dead_code))]
pub fn unknown(args: &[String]) -> Option<&str> {
    let mut it = args.iter().map(String::as_str);
    while let Some(a) = it.next() {
        if VALUED.contains(&a) {
            it.next();
        } else if !ALONE.contains(&a) {
            return Some(a);
        }
    }
    None
}

#[cfg(test)]
mod tests {
    use super::*;

    fn given(args: &[&str]) -> Vec<String> {
        args.iter().map(|a| a.to_string()).collect()
    }

    #[test]
    fn unknown_arguments_are_told() {
        assert_eq!(unknown(&given(&["--replay", "a.bskr", "--stay", "--options", "video"])), None);
        assert_eq!(unknown(&given(&["--stay", "--bnech"])), Some("--bnech"));
        // a value may look like a flag
        assert_eq!(unknown(&given(&["--say", "--hello"])), None);
    }

    /// Every flag the client reads is one it accepts: `--replay`, `--options` and `--display-of`
    /// once weren't, and left the run on the sign-in screen.
    #[test]
    fn every_flag_read_is_accepted() {
        fn scan(dir: &std::path::Path, found: &mut Vec<String>) {
            for e in std::fs::read_dir(dir).unwrap() {
                let path = e.unwrap().path();
                if path.is_dir() {
                    scan(&path, found);
                } else if path.extension().is_some_and(|e| e == "rs") && path.file_name() != Some("args.rs".as_ref()) {
                    let text = std::fs::read_to_string(&path).unwrap();
                    for part in text.split("\"--").skip(1) {
                        let name = part.split('"').next().unwrap();
                        if name.starts_with(|c: char| c.is_ascii_lowercase()) && name.chars().all(|c| c.is_ascii_lowercase() || c == '-') {
                            found.push(format!("--{name}"));
                        }
                    }
                }
            }
        }
        let mut found = Vec::new();
        scan(&std::path::Path::new(env!("CARGO_MANIFEST_DIR")).join("src"), &mut found);
        assert!(found.len() > 20, "{found:?}");
        for f in found {
            assert!(ALONE.contains(&f.as_str()) || VALUED.contains(&f.as_str()), "{f} is read but refused: add it to args.rs");
        }
    }
}
