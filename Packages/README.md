# Package baseline

The manifest is aligned with Unity Editor `6000.6.12f1` as of 2026-12-04:

- HDRP `17.6.0` (core package line for Unity 6000.6, see `Documentation/DECISIONS/ADR-003-HDRP.md`)
- Input System `1.20.1`
- AI Navigation `2.0.17`
- ProBuilder `6.1.4`

Unity may update package resolution metadata or add package dependencies on first open. Commit `Packages/manifest.json` and `Packages/packages-lock.json` after Unity resolves the packages. Do not manually fabricate `packages-lock.json`.
