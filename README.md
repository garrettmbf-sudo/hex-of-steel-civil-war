# Chickamauga 1863 · Standalone migration staging

**[Play the 0.9.1 test build](release/0.9.1/START%20HERE.md)**. This branch stages the source and release for a separate Chickamauga repository; it is not itself a new repository.

- `A-Nation-Asunder/`, `Optional-Harmony/`, `tools/`, `field-fire/`, `landscape-board/` and `command-rally/` are the development tree based on Registered Ground plus the assigned-HQ rally work.
- `release/0.9.1/` is the pinned release recipe. Run the PowerShell or Python assembler there. It does not pick up the development-only command-rally changes.
- [Development notes](DEVELOPMENT.md) · [Live playtest checklist](LIVE_PLAYTEST.md) · [Shared assets](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/main/shared).
- [Counter review PR #3](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/pull/3) stays separate and unmerged. This migration does not bless it as a release.

Source snapshot: `bb34aee2655990da8e2a04130d377ee855cbf0f3`. Release snapshot: `efe3ce944be438d237602e3341c8acbe6a5da3b3`. Prior branches and downloads remain available. Shared artwork is governed by source credits; copying an install package does not change its license.
