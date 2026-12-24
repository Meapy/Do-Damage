Release 2.7.9: the Key & Pet Storage takes Vials, Oryx's incantations and runes. Deploys the world server and the client; nobody is disconnected.

## For players

### Your vault
- **Key & Pet Storage takes more:** what unlocks the way to a dungeon now goes in with your keys: the Vial of Pure Darkness, Oryx's incantations (the Inferno's and Elysium's among them) and the Sword, Shield and Helmet Runes. It holds as many of each as it does of each key, and "Store all" takes them too.

## Details

### Vials, incantations and runes in the Key & Pet Storage
- What and why: asked for by the owner. A consumable whose effect is `ChangeObject` (it opens a locked portal, or lights a monument) now counts as a key, next to those that make a portal. In `KeyPetStore.KindOf` and the client's `keypets.rs` `half_of`, which must agree; `KeyPetStorage.cs` says so when it refuses something else.
- World server and client redeploy; nobody is disconnected. With only one side new, these items just can't be stored or aren't shown. No Redis changes: they're kept in `keyPets.<account>` like any key.

## Checks

- `KeyPetStoreTests` names nine of these items as keys, from the game's own data. The client's storage tests pass, the world server builds without warnings, and the wiki's vault page was built. Not tried in game.
