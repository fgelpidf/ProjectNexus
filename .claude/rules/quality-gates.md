---
paths:
  - "Assets/**/*.cs"
  - "Tools/**/*.ps1"
  - "Documentation/**/*.md"
---
# Quality gates

- Run a compile check after code changes when Unity is available.
- Add EditMode tests for pure rules/state logic and PlayMode tests for scene/runtime integration.
- Run tests before marking a milestone complete.
- A test not run is NOT VERIFIED, not PASS.
- Do not delete/skip failing tests to make a run green.
- Update `Documentation/PROGRESS.md` with command, date, result, and environment.
- Never claim a build exists unless the file exists and the process exited successfully.
