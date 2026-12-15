# Clash of Corps — Battle Line 0.2a (native source candidate)

This is an opt-in **source** add-on, not a compiled game release. It targets the exact user-supplied Brotherton — Clash of Corps 0.1.1 (Hex of Steel 8.5.2+). The original ZIP, DLLs, maps, command and supply renderers and balance tables are unchanged.

## What the add-on implements in source
- Friendly front-edge marks use the original Field runtime's `Board.Bearing`, `Arc.OffsetFromBearing`, and `MarkGeometry.Direction`, not independent facing state. A selected brigade shows all six edge sectors, with solid / broken / triple ticks and distinct tones; an assumed front is broken rather than passed off as calibrated.
- Readiness uses `ModStore.Strain` and `Cohesion.Band`. Four, three, two or one lit pips represent fresh, worked, worn and spent. The stock morale, HP, supply, ammunition and moves remain separate. Pips are suppressed if the original cohesion hooks or persistent store are unavailable.
- Selection emphasizes the selected division (or all brigades for corps command). A short dotted connector indicates measured, same-division, adjacent, laterally aligned infantry fronts within one half-face. This is a visual cue, **not** a combat modifier.
- Original command and supply lines remain untouched; don't risk losing the feature that already works. The next enhancement should style those real renderers after the exact source is recovered, not infer supply paths.
- Friendlies only, active local human turn only, original `Board.Active` guard plus exact scenario title, no editor/multiplayer/NATO overlays. Pooled sprites, no colliders or input hooks, no saved-state writes. Failed update stands down and destroys its sprites.

## Build on Windows (close the game first)
Unzip this source kit anywhere outside the mod directory. In PowerShell from this folder:

```powershell
.\Build-BattleLine.ps1 -ModRoot 'C:\path\ANA-Clash-of-Corps' -Managed 'C:\path\Hex of Steel_Data\Managed' -HarmonyDll 'C:\path\HarmonyCore\Libraries\0Harmony.dll'
```

Use actual paths from your installation, not the examples. By default it compiles a new DLL beside the source only. Add `-Install` to copy that one DLL into the existing mod, only after successful compilation. Requires the Windows .NET Framework C# compiler (or pass `-CompilerPath` to a compatible C# 5 compiler). The script checks the exact base Field DLL SHA-256 and the manifest; it will not replace a previous add-on. If scripts are restricted, use a normal authorized PowerShell session or inspect and run the compiler commands manually. Do not enable two ANA mods together.

Rollback: close the game and remove `Libraries/Ana.BattleLine.Visual.dll` only. Original mod untouched. Optional empty files at mod root: `HideBattleLineFronts.option`, `HideBattleLineReadiness.option`, `HideBattleLineContinuity.option`. Existing `HideFieldMarks.option` suppresses this entire visual layer. Restart to apply.

## Acceptance gate
Before promotion, compile against the actual game/HarmonyCore assemblies, confirm both add-on and existing Field runtime register, test both sides, all native facings including unobserved directions, unit selection and HQ selection, rear/flank marks, readiness transitions, fog, native icons at ordinary zoom, command/supply lines, save/reload and mod removal. Verify no unexpected combat delta and no extra Harmony gameplay patches. Do not trust a visual marker as a new legality or fire prediction. In the current source, readiness pips are anchored to the bottom of sprite bounds; inspect for overlap with native icons. No live test or compiled binary was available in the development environment.

## Exact baseline
- ZIP SHA-256 `b9419eb5f8936c21d3d080d928829621ccd39e2723ebeeeb748f2d64ea2f974d`; 32,500,208 bytes; 272 entries, 255 regular files, all CRC checks passed.
- `Ana.Brotherton.Field.dll` SHA-256 `7db4045cc747609d4968dcc39466eda424b3cd476ddc68bdbe5f1093113a097a`.
- Public CLI metadata inspected in the actual DLL: `Board`, `Arc`, `MarkGeometry`, `ModStore`, `Cohesion`, `Formation`, `HexGrid`, `FieldRules` APIs. Exact Harmony owner IDs confirmed in its Unicode strings. Native game assemblies not included; metadata inspection does not substitute for compiling and testing in Unity.
