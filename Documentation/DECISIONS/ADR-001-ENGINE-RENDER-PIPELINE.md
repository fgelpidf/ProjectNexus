# ADR-001 — Unity version and render pipeline

- **Status:** Accepted; la scelta della render pipeline è superata da ADR-003
- **Date:** 2026-12-04

## Context

The project is a new Windows-only FPS with C# and an Advanced (not AAA) visual target. Unity's current release archive lists `6000.6.12f1`, released on 2026-12-03. Unity labels 6000.6 as Current/Supported and 6000.3 as LTS.

Unity's 2026 render pipeline strategy states that active development is focused on URP, while HDRP is maintained primarily for stability; Unity recommends URP for new titles. For a new project with scalability and maintainability as goals, this weighs more strongly than the assumption that HDRP must be used for any high-quality game.

## Decision

- Unity Editor: `6000.6.12f1`.
- Render pipeline: URP `17.6.0`.
- Input: Input System `1.20.1`.
- AI Navigation: `2.0.17`.
- ProBuilder: `6.1.4`.

Core packages such as URP are kept aligned with the Editor. Re-check Unity release notes/package documentation before upgrading.

## Consequences

Positive:
- Aligns with Unity's active rendering investment.
- Easier performance scaling and asset reuse across a broad range of hardware.
- Advanced look remains achievable with lighting, PBR, Shader Graph, post-processing, decals and controlled VFX.

Trade-offs:
- Some HDRP-specific effects/workflows are unavailable or require alternatives.
- The current `6000.6` line is Supported, not LTS; Unity 6000.3 remains the LTS option at this date.

## Revisit when

- A must-have rendering feature is only practical in HDRP.
- The target hardware is fixed to high-end PC and the team accepts the maintenance trade-off.
- Unity changes its published pipeline strategy.

## Sources

- Unity release archive: https://unity.com/releases/editor/archive
- Unity support lifecycle: https://unity.com/releases/unity-6/support
- Unity 6000.6.12f1 release notes: https://unity.com/releases/editor/whats-new/6000.6.12f1
- Unity render pipeline strategy (2026): https://discussions.unity.com/t/render-pipelines-strategy-for-2026/1710004
