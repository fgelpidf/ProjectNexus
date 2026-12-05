# PROJECT NEXUS — Claude Code Instructions

## Mission
Develop PROJECT NEXUS, an advanced-quality, single-player first-person arena shooter for Windows x64 using Unity 6.6.12f1, C#, and HDRP. Work incrementally toward a playable, tested Windows build.

## Mandatory first reads
Before changing files, read:
- `Documentation/PROGRESS.md`
- `Documentation/00_PRODUCT_BRIEF.md`
- `Documentation/01_GAME_DESIGN_DOCUMENT.md`
- `Documentation/02_TECHNICAL_ARCHITECTURE.md`
- `Documentation/03_ROADMAP.md`
- `Documentation/04_ACCEPTANCE_CRITERIA.md`
- `Documentation/05_ART_DIRECTION.md`

## Historical archive
`Documentation/Archive/` holds executed or superseded documents (index in its `README.md`). They are history, not instructions: do not read them at session start, follow, update or treat them as requirements. Open one only to understand why or how something was done; if it conflicts with a current document, the current one wins. When a prompt, plan or spec is completed or superseded, move it there and add it to the index.

## Technical baseline
- Unity Editor: `6000.6.12f1` (current Supported release on 2026-12-04).
- Rendering: HDRP 17.6.0 (`Documentation/DECISIONS/ADR-003-HDRP.md`); changing pipeline needs a new ADR.
- Art direction and asset rules: `Documentation/05_ART_DIRECTION.md`, `12_ASSET_PIPELINE.md`, `14_VISUAL_QA_CHECKLIST.md`.
- C#: use syntax and APIs supported by the selected Unity Editor/runtime profile; do not assume the latest standalone .NET runtime APIs are available inside Unity.
- Packages: preserve the versions in `Packages/manifest.json` unless compatibility evidence requires a change.
- Inputs: Unity Input System (New).
- Navigation: Unity AI Navigation/NavMesh.
- Grayboxing: ProBuilder and primitive meshes.
- Tests: Unity Test Framework, EditMode and PlayMode.
- Target: Windows x64 Standalone.

## Product constraints
- Single-player only. No multiplayer, account system, backend, cloud save, or monetization in the initial scope.
- Core loop: menu → arena → ten escalating waves → elite encounter → victory/game over.
- Build an enjoyable graybox before spending time on final art.
- Use generated/procedural placeholders where useful, but never represent them as final production assets.
- Do not purchase, download, or add paid/licensed third-party assets without explicit user approval.
- Treat `References/Visual/` as art direction only. Do not use concept images as in-game textures, models, UI screenshots, or finished assets.

## Engineering principles
- Keep gameplay, presentation, configuration, and infrastructure separate.
- Use ScriptableObjects for tunable data (weapons, enemies, waves, difficulty, pickups).
- Prefer composition and interfaces over deep inheritance.
- No monolithic GameManager. A thin GameFlow/Bootstrap may coordinate top-level state only.
- Avoid global singletons unless there is a measured need and a documented reason.
- Avoid unnecessary frameworks, ECS/DOTS, networking, DI containers, and backend dependencies.
- Use object pooling for repeated projectiles, enemies, and VFX when profiling or spawn frequency justifies it.
- Use events/interfaces to avoid hard UI-to-gameplay coupling.
- Keep scene/prefab changes reproducible via Unity Editor scripts where practical.
- Do not manually edit Unity scene YAML unless there is no safer alternative.

## Workflow
1. Inspect the repository and current Unity state; never assume a file or scene exists.
2. State the milestone and acceptance criteria being addressed.
3. Plan the smallest complete implementation.
4. Implement; do not leave TODOs or pseudo-code in a feature claimed as complete.
5. Run compilation, targeted EditMode/PlayMode tests, and a build when appropriate.
6. Inspect logs and fix errors before marking the milestone complete.
7. Update `Documentation/PROGRESS.md`, tests, and relevant architecture decisions.
8. Report changed files, verification performed, results, and remaining blockers.

## Autonomy and approval boundaries
- Proceed through the roadmap without asking for approval at every small step.
- Ask before paid assets, external services/accounts, destructive deletion of user content, major scope changes, or switching the engine/render pipeline.
- Do not claim to have visually inspected Play Mode unless an actual Play Mode run or screenshot was obtained.
- Do not claim a Windows build succeeded unless the build command completed successfully and the output exists.
- If Unity Editor cannot be launched or tested in the current environment, say so plainly and provide the exact manual verification step.

## C# conventions
- Namespaces start with `ProjectNexus`.
- PascalCase for types/methods/properties; camelCase for locals/parameters; `_camelCase` for private serialized fields.
- Prefer `[SerializeField] private` over public mutable fields.
- Validate Inspector references in `Awake`/`OnValidate` where appropriate.
- Avoid allocations in per-frame methods unless justified.
- Keep `Update`/`FixedUpdate` responsibilities clear.
- Use `Time.deltaTime` or `Time.fixedDeltaTime` appropriately.
- Avoid hard-coded balance values in behaviours; move them to ScriptableObjects.
- Add XML docs to public APIs where they improve clarity, not mechanically on every member.

## Git
- Feature-first branches: `feature/<area>-<short-name>`, `fix/<area>-<short-name>`, `chore/<short-name>`.
- Keep `main` releasable and use `develop` as integration branch if the repository uses GitFlow.
- Never add Unity-generated `Library/`, `Temp/`, `Obj/`, `Builds/`, logs, or local IDE state to Git.
