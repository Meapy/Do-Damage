//! Hello carries the account name and password sealed for the world server, base64-encoded.
//!
//! - A server that gives its own key in `/char/list` (`<HelloKey>`: RSA 2048, base64 DER
//!   SubjectPublicKeyInfo, kept by the servers in Redis and never in the repository) gets them
//!   sealed with it, RSA-OAEP with SHA-256, marked `k2:` (the server's `Shared/database/HelloKey.cs`).
//! - Otherwise the legacy key below (PKCS#1 v1.5; `Parameters.RSA_PUBLIC_KEY` in the AIR client,
//!   its private half the world server's `networking/RSA.cs`). That private half has long been
//!   public, so it hides nothing: only the connection's own encryption (the gateway's wss) does.

use base64::Engine;
use rsa::pkcs8::DecodePublicKey;
use rsa::{Oaep, Pkcs1v15Encrypt, PublicKey};

const LEGACY_KEY: &str = "-----BEGIN PUBLIC KEY-----
MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQDTa2VXtjKzQ8HO2hCRuXZPhezl
0HcWdO0QxUhz1b+N5xJIXjvPGYpawLnJHgVgjcTI4dqDW9sthI3hEActKdKV6Zm/
dpPMuCvgEXq1ajOcr8WEX+pDji5kr9ELH0iZjjlvgfzUiOBI6q4ba3SRYiAJFgOo
e1TCC1sDk+rDZEPcMwIDAQAB
-----END PUBLIC KEY-----";

/// What marks a field sealed with the server's own key.
const SEALED: &str = "k2:";

/// The `GAME_VERSION` the world server expects in Hello (`Parameters.as`).
pub const BUILD_VERSION: &str = "1.0.0";

/// Seal for Hello: with the server's key (`hello_key`, `CharList::hello_key`) when it gave one,
/// else the legacy key. An empty string stays empty, as the server expects.
pub fn seal(hello_key: &str, text: &str) -> String {
    if text.is_empty() {
        return String::new();
    }
    let b64 = base64::engine::general_purpose::STANDARD;
    let server_key = b64
        .decode(hello_key.trim())
        .ok()
        .and_then(|der| PublicKey::from_public_key_der(&der).ok());
    if let Some(key) = server_key {
        match key.encrypt(&mut rand::rng(), Oaep::<sha2::Sha256>::new(), text.as_bytes()) {
            Ok(data) => return format!("{SEALED}{}", b64.encode(data)),
            Err(e) => log::warn!("sealing for Hello with the server's key: {e}; using the legacy key"),
        }
    } else if !hello_key.is_empty() {
        log::warn!("the server's Hello key doesn't read; using the legacy key");
    }
    let key = PublicKey::from_public_key_pem(LEGACY_KEY).expect("built-in key parses");
    let data = key
        .encrypt(&mut rand::rng(), Pkcs1v15Encrypt, text.as_bytes())
        .expect("account names and passwords fit one RSA block");
    b64.encode(data)
}

#[cfg(test)]
mod tests {
    use super::*;
    use rsa::pkcs1::DecodeRsaPrivateKey;
    use rsa::pkcs8::EncodePublicKey;

    /// The legacy key's private half, public long since (the world server's RSA.cs), to check
    /// that what older servers expect still opens there.
    const LEGACY_PRIVATE: &str = "-----BEGIN RSA PRIVATE KEY-----
MIICXgIBAAKBgQDTa2VXtjKzQ8HO2hCRuXZPhezl0HcWdO0QxUhz1b+N5xJIXjvP
GYpawLnJHgVgjcTI4dqDW9sthI3hEActKdKV6Zm/dpPMuCvgEXq1ajOcr8WEX+pD
ji5kr9ELH0iZjjlvgfzUiOBI6q4ba3SRYiAJFgOoe1TCC1sDk+rDZEPcMwIDAQAB
AoGBAKB+m81NFAoAOuVjp0Zoy0atPVxst6rFkp2zlj/RGPyJWNi1KKQcGGqyeZcS
gjR9CtEQm0gy+B0Czo33E+uWHzSrh80lvmYxeHVgPfnyKf1bfCRvYdmm5YsWnvhV
Dsif5kC8BWfH9wxdmY3Li7UC38kzcqzYAbpMhBDFMtDh/xIJAkEA6uwmAbXk3sth
9GibetDdudJDSk2Xbf10GF2aiRlfHeKCj5OPwR/3rI0RBVcuA9LAPuYgWIJHEvWa
goQmjFI6RwJBAOZjaqd8ljbmhDEsQBrIxU2IBRLND8hJlmH/dSfkfq6GaptYtLdf
o7/caVCIDdmotNsmcUfiGIM9GR55DI0GGLUCQQCNtJzIc1v3OF+B+oeu8caNjFOi
wmMRqc0Z1XyeLnu9nyB6Utxn9kyD/SPDQO80xy/HwTDJsuwEd7oX+Hb4NbGJAkAC
dfVhrJb+JyAqVkqo/pP87AMB3GbawM52ZYAe2PXxb0YcOqpTexYIqpYFYi6jsIWe
AZ8cIXIZlMF77dcQeowxAkEAgCEggW6P+y0GKQDazGQiFEbq/tmu7vw/YqTnmEbP
aaLMuU/Y0INAj0MidC1vxVhS69+ceUK9WDxuAGULPYDYNw==
-----END RSA PRIVATE KEY-----";

    #[test]
    fn without_a_server_key_the_legacy_key() {
        let private = rsa::PrivateKey::from_pkcs1_pem(LEGACY_PRIVATE).unwrap();
        for given in ["", "not a key"] {
            let sealed = seal(given, "someone@example.com");
            assert!(!sealed.starts_with(SEALED));
            let opened = private.decrypt(Pkcs1v15Encrypt, &base64::engine::general_purpose::STANDARD.decode(sealed).unwrap()).unwrap();
            assert_eq!(opened, b"someone@example.com");
        }
        assert_eq!(seal("", ""), "");
    }

    #[test]
    fn with_the_server_key_only_it_opens() {
        // as the server makes it (RSA 2048) and gives it (base64 DER SubjectPublicKeyInfo)
        let private = rsa::PrivateKey::new(&mut rand::rng(), 2048).unwrap();
        let given = base64::engine::general_purpose::STANDARD.encode(private.to_public_key().to_public_key_der().unwrap().as_bytes());
        let sealed = seal(&given, "bsk1.a-token");
        let data = base64::engine::general_purpose::STANDARD.decode(sealed.strip_prefix(SEALED).expect("marked")).unwrap();
        assert_eq!(private.decrypt(Oaep::<sha2::Sha256>::new(), &data).unwrap(), b"bsk1.a-token");
        // not with the legacy key's padding, nor by anyone else
        // (wrong v1.5 padding opens as made-up bytes, not an error, so its timing tells nothing)
        assert_ne!(private.decrypt(Pkcs1v15Encrypt, &data).ok().as_deref(), Some(&b"bsk1.a-token"[..]));
        let legacy = rsa::PrivateKey::from_pkcs1_pem(LEGACY_PRIVATE).unwrap();
        assert!(legacy.decrypt(Oaep::<sha2::Sha256>::new(), &data).is_err());
        assert_ne!(seal(&given, "bsk1.a-token"), seal(&given, "bsk1.a-token"));
        assert_eq!(seal(&given, ""), "");
    }
}
