# Chickamauga · Terrain Lens

**Latest update:** [Roadbook](ROADBOOK.md) adds registered roads and landmarks plus base cost for the native plotted march.
A small in-game readability update for the existing Chickamauga Diorama Ground (HD or SD). No map files, counters or saved games are replaced.

[Download the Terrain Lens updater](../dist/Chickamauga%20Terrain%20Lens%20-%20Updater.zip) · [Diorama Ground](DIORAMA-GROUND.md)

## Install and play

1. Start with the local Chickamauga 0.9.1 mod and registered landscape add-on, preferably Diorama Ground, with HarmonyCore enabled. Close Hex of Steel.
2. Merge the archive’s `A-Nation-Asunder` folder into the existing mod. This replaces only `Libraries/Ana.Landscape.dll`. Keep your existing ground art. Back up the old DLL if you want a one-file rollback.
3. With native tile information enabled, hover over a visible hex **before** committing a move. The tile panel shows its terrain and surveyed elevation alongside the game's existing movement cost and cover. At the crossings it identifies Reed’s, Alexander’s or the Mills. A visible demolished crossing is named as such instead of advertising its intact crossing cost.
4. With the stock movement-path preview enabled, select a brigade and hover over a legal destination. The game’s actual plotted path uses a fine warm trace and a smaller endpoint, without obscuring the art or drawing an independently calculated route.

## What a brigade is trading off

| Ground | Base entry cost | Native protection |
|---|---:|---:|
| Open field | 2 | 0 |
| Road through a clearing | 1 | 0 |
| Woodland road | 1 | 12 |
| Woods off the road | 3 | 20 |
| Ridge | 3 | 12 |
| Intact timber bridge | 2 | 0 |

At Reed’s, read the road and the crossing together. A road through woods preserves some native protection, but it is not as protective as the full woods. A ridge is not a road and does not inherit its cheap approach. These are base terrain values, not total route cost or a promise of passage. Elevation in feet is sampled cartographic height, not a second combat modifier. Unit allowance, visibility, movement restrictions and zone of control stay native. The add-on gives no new information on obscured bridge states or enemy positions.

## Verification

- Compiled against the pinned official Hex of Steel Harmony SDK (.NET Standard 2.1); zero build errors, one existing framework-reference warning.
- Verified the two hook signatures and native tile panel field types, all 1,015 elevations and labels against the registered board and tile CSV, four named bridge cells, route width limits and the two scenario names. No changes to unit stats, native map topology, art registration or save format.
- This was verified offline. The new styling and text fit have not been checked in the Windows Steam client.

To reproduce, build `landscape-board/src/Ana.Landscape.csproj` in Release with `-p:HosSdkReferences=SDK_LIBRARIES`. Then run:
```sh
dotnet run --project landscape-board/tools/CheckTerrainLens -c Release -- \
  SDK_LIBRARIES landscape-board/src/bin/Release/netstandard2.1/Ana.Landscape.dll \
  tools/Data/Chickamauga.json A-Nation-Asunder/CSV/Tiles.csv
```
