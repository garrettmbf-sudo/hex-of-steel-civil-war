# Vicksburg 0.11.1-test — polish candidate

Built from the requested `1b156cdcee3d59c0f0ce0276152f82118beff284` revision, retaining the previous readable counters and requested clockwise battlefield view.

## What to test

Enable **HarmonyCore** and **A Nation Asunder - Vicksburg 1863 (Polish Test)**. For a clean baseline, use this ANA title alone; the other Civil War faction mods share faction keys.

Start a **new** `ANA - Vicksburg 1863 - Campaign - Confederate` scenario. This is the long operation: April 30–July 8, 70 daily rounds, 21 opening counters and 27 scheduled arrivals. Existing campaign saves retain their original native river geography and are not converted by installing an atlas. Saved games are preserved.

Use **Complex Supplies**, with infinite ammo and fuel off. Purchases and research remain disabled by the scenario. The Union remains the native AI opponent; this polish does not claim a newly implemented Union AI or a balanced full-campaign result.

Check the Mississippi bend around De Soto Point, the city and bluff relief, the side-by-side road/rail corridor, the Big Black crossings, readable counter names and the clockwise view. Try a normal move and a turn of the Union AI, then save and reload.

The separate `Assaults - Confederate` battle retains its detailed works and 67 opening counters. Its 20 rounds remain abstract; they are not newly modeled historical days. Existing tactical scenarios and their mechanics are preserved.

## What changed

- Corrected 0.10 native Campaign maps combined with the 0.11 HD/SD Transport Atlas.
- Upright named counters, restrained counter scale, fog-safe fallback and clockwise presentation carried forward into the latest Atlas renderer.
- Clear texture-selection diagnostics, four exact scenario scopes, legacy-save geography protection and 4,096-pixel texture support.
- No added combat bonuses, free supplies, reinforcement changes or unit-stat edits.

## Checked

Inert native-map read-back, all asset bindings, landing/bridge/rail topology, 7,449 registered centers, 936,000 seam probes, six texture-limit fixtures, 32,614 tactical sight pairs, two-sided victory deadlines and 182 siege/arrival/serialization checks passed. A fresh source review found no important new regressions. Full campaign balance and long-run performance still require played evidence.

The distributed Atlas DLL was compiled directly with Roslyn against the matching game/runtime references, treating compiler warnings as errors. The existing netstandard project with `HosSdkReferences` pointing to the authoring SDK still reports MSB3277 for the SDK's System.Net.Http reference; strict MSBuild is not claimed to pass. No SDK or game reference DLLs are redistributed. The presentation fixtures live in `vicksburg/atlas/check/presentation`; existing atlas, native rule and siege fixtures remain in their respective check projects.

To repeat that build, run `python vicksburg/atlas/build_runtime.py --dotnet <local-dotnet.exe> --sdk <matching-authoring-Libraries> --managed <game-Managed> --output <Ana.VicksAtlas.dll>`. It checks that the authoring SDK's game assembly exactly matches the installed one and does not install anything.
