# Vicksburg polish test — 0.11.1-test

Baseline requested by the user: `1b156cdcee3d59c0f0ce0276152f82118beff284`.

The user authorized a polish run using the established preferences and installation of the strongest checked candidate for Confederate playtesting. This pass integrates the linked revision rather than replacing it with the earlier 0.9 map.

## Implemented

- Applied the checksum-verified 0.10 corrected native campaign maps and 0.11 Transport Atlas. The corrected Mississippi bend and the matching HD/SD textures travel together.
- Kept legacy campaign artwork separate from corrected-map artwork. Existing saves are preserved; a fresh Campaign is required to test the corrected river geography.
- Retained the 114 readable counter faces, 22 existing officer likenesses, and the requested clockwise 90-degree view. Printed sprites are reset after native facing, without changing unit-facing rules or other combat values. NATO mode retains native rotation.
- Integrated the previous fog-safe counter fallback and restrained counter scale into the new Atlas source. The renderer logs which registered plate it actually loads.
- Representation cleanup preserves a freshly supplied native rotation. The final review verified that normal NATO switching already reapplies native rotation afterward; this is cleanup hardening, not a claimed previously observed NATO failure.
- Preserved all five gameplay modules. This pass does not pretend a new Union AI or a newly balanced campaign has been built.

## Verification

- Inert NRBF read-back: four scenario variants, 7,449 source cells, 70 daily campaign rounds, 20 abstract tactical rounds, 21 campaign opening units, 27 campaign arrivals, and 67 tactical counters.
- Exactly 17 campaign cells become water and eight become land, as in the linked release. Vaughn alone moves from the restored river slot to the documented inland slot.
- Existing road/rail edges and objectives remain reachable. The Mississippi does not gain a land crossing; the Big Black needs one of its registered crossings.
- Every declared counter, terrain graphic, movement sound and attack sound exists.
- Atlas center registration and 936,000 seam probes passed. Six texture-limit and fallback fixtures passed.
- The real Desk/Rules/Fire assemblies passed scope, two-sided deadline, blocked arrival, battery range/deployment and 32,614 directed tactical sight checks.
- The real Siege assembly passed 182 corridor, ration, delayed-convoy, reinforcement and native event serialization checks.
- Atlas compiles directly with Roslyn against the matching game/runtime references, with warnings treated as errors. The stock netstandard project reports an SDK reference conflict (MSB3277: System.Net.Http 4.1.2 versus the game's 4.2); strict MSBuild therefore does not pass. The distributed DLL uses the checked direct compilation, without changing runtime dependencies or suppressing compiler warnings. The isolated native event serialization fixture emits the expected obsolete-BinaryFormatter warning; it serializes only a new internal fixture, never a user's save.
- Fixed the atlas check project's glob so the nested presentation fixture does not create a second top-level entry point; the original atlas project then runs successfully.

Installed after confirming Hex of Steel was closed. Seven changed files were copied with backups and SHA-256 read-back; every other installed Vicksburg file retained its pre-install hash. Saves and other mods were untouched. Receipt: `backups/20261207-150920-polish-0.11.1-test/receipt.json` in the local polish workspace. The test package retains the earlier 114 readable cards, tactical ground art and clockwise marker already installed.

Live Steam playtesting has not been performed for this candidate. Automated fixture results do not establish full-campaign balance or AI quality.

## Review

A fresh read-only review found no important new correctness, geography, or gameplay-scope regressions. It checked native method ordering, legacy/corrected atlas separation, camera input handling, and the limits of these verification claims.
