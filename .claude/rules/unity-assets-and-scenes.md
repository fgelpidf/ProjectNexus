---
paths:
  - "Assets/**/*.unity"
  - "Assets/**/*.prefab"
  - "Assets/**/*.asset"
  - "Assets/**/*.mat"
---
# Unity scene and asset rules

- Prefer creating/updating scenes and prefabs through the Unity Editor or deterministic Editor scripts.
- Do not hand-edit scene/prefab YAML unless unavoidable and reviewed.
- Keep GUID/meta files under version control.
- Use prefixes documented in `Documentation/02_TECHNICAL_ARCHITECTURE.md`.
- Never overwrite user-authored assets without inspection.
- Keep concept art in `References/Visual`; do not import it as a production texture by default.
- For external assets, record source URL, license, author, version, HDRP compatibility and modifications in `Documentation/ASSET_REGISTER.md`.
