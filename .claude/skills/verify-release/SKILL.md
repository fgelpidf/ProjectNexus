---
name: verify-release
description: Run the final PROJECT NEXUS quality gate and produce a release verification report.
---
# Verify release

1. Read the release checklist and all milestone acceptance criteria.
2. Confirm Unity Editor and Windows Build Support availability.
3. Run all EditMode and PlayMode tests available.
4. Produce a non-development Windows x64 build.
5. Verify the executable and required data files exist.
6. Run a smoke test of menu, new run, combat, pause, death, victory, restart and exit.
7. Record machine, Editor version, graphics quality, resolution, test outputs and known issues.
8. Do not mark the release as READY if any critical path is untested or if the executable fails to launch.
