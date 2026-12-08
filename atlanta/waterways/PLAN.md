# Atlanta waterways implementation plan

> Execute inline using superpowers:executing-plans. One fresh whole-change review before installation.

**Goal:** Match Atlanta 0.6.18 rivers and roads to playable terrain and enable native purchased pontoons with asymmetric procurement.

**Architecture:** Official 0.6.18 core, native CSV bridge profiles, source-generated wide-water/road terrain, matching complete crossing plates. Stage and test in an isolated worktree.

**Stack:** Python, Pillow, NumPy, SciPy, rasterio, native CSV and installed SDK; existing atlas and north-up C# runtimes.

**Spec:** DESIGN.md.

- [ ] Capture native terrain, bridge/rail and source-hash baseline.
- [ ] Write failing tests for water footprint width/continuity, road connectivity and pontoon definitions; implement independent geometry helpers.
- [ ] Add purchased bridge profiles and code-drawn support symbols; verify native CSV and reserve deployment contracts.
- [ ] Generate wide-water terrain and smooth roads; rebuild crossing/settlement plates so old art cannot cover new water.
- [ ] Stage 0.6.18 core/flags, corrected roster, terrain and loader; verify map/rail preservation.
- [ ] Offline tests, visual proofs, live crossing/Resaca checks, fresh review, guarded installation and draft PR on codex/atlanta-waterways.

## Ledger

- Worktree base: 19d6415983a1751d02ee12477cf4d9eef9e8ecc5. Dotbot's branch stays untouched.
- Verified 0.6.18 ZIP blob SHA1: 22fb2b8db896666c8e72b1c2ccaf51af98f74e3e. Runtime, manifest and two approved flags. No install changes yet.
- Installed CSV: 45 units, two engineers, no pontoons.
- Native CanMoveOnRivers excludes IsEngineers alone. ReservePanelGO supports BuiltByEngineers/IsPontoonBridge construction on neighboring river/destroyed-bridge tiles.
- Baseline verify-geography.py passes from repo root. Earlier wrong-cwd invocation was not a geographic failure.
- Codex worktree is readable but sandbox does not grant ordinary writes there. Edit source copies in the authorized workspace and synchronize explicit files through reviewed filesystem calls; do not alter the other checkout.
