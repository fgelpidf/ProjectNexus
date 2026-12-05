# Asset folders

The folders under `_Project` are reserved for game-owned content. Keep store/vendor content under `Assets/ThirdParty/<VendorOrPackage>` and preserve its license/readme.

Recommended structure:

- `Art/Characters/` — player/enemy meshes and rigs.
- `Art/Environment/` — modular arena kits and props.
- `Art/Weapons/` — weapon meshes and first-person view models.
- `Audio/` — SFX, ambience and music.
- `Data/` — ScriptableObject definitions.
- `Materials/` — HDRP materials and shader graphs.
- `Prefabs/` — runtime prefabs.
- `Scenes/` — project scenes.
- `Scripts/` — runtime code.
- `UI/` — fonts, sprites, UI Toolkit/UXML/USS or Canvas assets.
- `VFX/` — particles, VFX Graph and impact effects.

Third-party packages are not versioned in Git. Add provenance/licensing entries to `Documentation/ASSET_REGISTER.md` before integrating external assets.
